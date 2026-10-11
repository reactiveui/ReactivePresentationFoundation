// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF component connection behavior for the x:ConnectionId directive.</summary>
public sealed class XamlConnectionIdParityTests
{
    /// <summary>The automatically assigned root connection identifier.</summary>
    private const int AutomaticConnectionId = 0;

    /// <summary>A representative generated connection identifier.</summary>
    private const int SampleConnectionId = 42;

    /// <summary>A representative nested-object connection identifier.</summary>
    private const int NestedConnectionId = 17;

    /// <summary>The expected callback count for root auto-connect followed by one explicit identifier.</summary>
    private const int RootConnectionCount = 2;

    /// <summary>The expected callback and alias event count for an aliased root connection.</summary>
    private const int AliasConnectionEventCount = 3;

    /// <summary>The expected connection count for an unconnected local root.</summary>
    private const int NoConnectionCount = 0;

    /// <summary>An unsupported boxed value used to exercise the native integer cast failure.</summary>
    private const long UnsupportedConnectionId = 42L;

    /// <summary>Connects constructed and caller-supplied roots with the automatic root callback kept distinct.</summary>
    /// <param name="supplied">Whether the caller provides the root object.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RootConnectionDirectiveFollowsAutomaticConnection(bool supplied)
    {
        var schema = new XamlSchemaContext();
        var existing = supplied ? new ConnectorRoot() : null;
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = existing });
        var rootType = schema.GetXamlType(typeof(ConnectorRoot));
        writer.WriteStartObject(rootType);
        WriteConnectionId(writer, SampleConnectionId);
        writer.WriteEndObject();

        var root = (ConnectorRoot)writer.Result;
        await Assert.That(root).IsSameReferenceAs(existing ?? root);
        await Assert.That(root.Connections.Count).IsEqualTo(RootConnectionCount);
        await Assert.That(root.Connections[0].Id).IsEqualTo(AutomaticConnectionId);
        await Assert.That(root.Connections[0].Target).IsSameReferenceAs(root);
        await Assert.That(root.Connections[1].Id).IsEqualTo(SampleConnectionId);
        await Assert.That(root.Connections[1].Target).IsSameReferenceAs(root);
    }

    /// <summary>Converts textual and boxed integer identifiers before calling the root connector.</summary>
    /// <param name="value">The XAML value to assign.</param>
    /// <param name="expectedId">The identifier expected by the connector.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(SampleConnectionId, SampleConnectionId)]
    [Arguments("42", SampleConnectionId)]
    [Arguments("-5", -5)]
    public async Task ConnectionIdUsesInt32Conversion(object value, int expectedId)
    {
        using var writer = new XamlObjectWriter(new());
        var rootType = writer.SchemaContext.GetXamlType(typeof(ConnectorRoot));
        writer.WriteStartObject(rootType);
        WriteConnectionId(writer, value);
        writer.WriteEndObject();

        var root = (ConnectorRoot)writer.Result;
        await Assert.That(root.Connections.Count).IsEqualTo(RootConnectionCount);
        await Assert.That(root.Connections[1].Id).IsEqualTo(expectedId);
    }

    /// <summary>Converts the identifier before assigning its XamlType alias and before invoking the connector.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConnectionIdConvertsBeforeAliasAssignmentAndConnectorCall()
    {
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema);
        writer.WriteStartObject(new ConnectionAliasType(schema));
        WriteConnectionId(writer, "42");
        writer.WriteEndObject();

        var root = (ConnectorRoot)writer.Result;
        await Assert.That(root.ConnectionAlias).IsTypeOf<int>();
        await Assert.That(root.ConnectionAlias).IsEqualTo(SampleConnectionId);
        await Assert.That(root.Events.Count).IsEqualTo(AliasConnectionEventCount);
        await Assert.That(root.Events[0]).IsEqualTo($"Connect:{AutomaticConnectionId}");
        await Assert.That(root.Events[1]).IsEqualTo("Alias:Int32:42");
        await Assert.That(root.Events[2]).IsEqualTo($"Connect:{SampleConnectionId}");
    }

    /// <summary>Calls the document connector with the current nested target instance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedConnectionIdUsesCurrentObjectAsTarget()
    {
        using var writer = new XamlObjectWriter(new());
        var schema = writer.SchemaContext;
        var rootType = schema.GetXamlType(typeof(ConnectorRoot));
        var childType = schema.GetXamlType(typeof(ConnectionTarget));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(ConnectorRoot.Child)));
        writer.WriteStartObject(childType);
        WriteConnectionId(writer, NestedConnectionId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();

        var root = (ConnectorRoot)writer.Result;
        await Assert.That(root.Connections.Count).IsEqualTo(RootConnectionCount);
        await Assert.That(root.Connections[0].Id).IsEqualTo(AutomaticConnectionId);
        await Assert.That(root.Connections[0].Target).IsSameReferenceAs(root);
        await Assert.That(root.Connections[1].Id).IsEqualTo(NestedConnectionId);
        await Assert.That(root.Connections[1].Target).IsSameReferenceAs(root.Child);
    }

    /// <summary>Uses saved context for explicit connection dispatch without auto-connecting the local root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SavedContextConnectionIdUsesEnclosingConnectorAndLocalTarget()
    {
        using var documentWriter = new XamlObjectWriter(new());
        var documentRootType = documentWriter.SchemaContext.GetXamlType(typeof(ConnectorRoot));
        documentWriter.WriteStartObject(documentRootType);
        documentWriter.WriteStartMember(documentRootType.GetMember(nameof(ConnectorRoot.Label)));
        documentWriter.WriteStartObject(documentWriter.SchemaContext.GetXamlType(typeof(CaptureWriterFactoryExtension)));
        documentWriter.WriteEndObject();
        documentWriter.WriteEndMember();
        documentWriter.WriteEndObject();

        var documentRoot = (ConnectorRoot)documentWriter.Result;
        await Assert.That(documentRoot.CapturedFactory).IsNotNull();
        using var childWriter = documentRoot.CapturedFactory!.GetXamlObjectWriter(new());
        var localRootType = childWriter.SchemaContext.GetXamlType(typeof(ConnectorRoot));
        var targetType = childWriter.SchemaContext.GetXamlType(typeof(ConnectionTarget));
        childWriter.WriteStartObject(localRootType);
        childWriter.WriteStartMember(localRootType.GetMember(nameof(ConnectorRoot.Child)));
        childWriter.WriteStartObject(targetType);
        WriteConnectionId(childWriter, SampleConnectionId);
        childWriter.WriteEndObject();
        childWriter.WriteEndMember();
        childWriter.WriteEndObject();

        var localRoot = (ConnectorRoot)childWriter.Result;
        await Assert.That(localRoot).IsNotSameReferenceAs(documentRoot);
        await Assert.That(documentRoot.Connections.Count).IsEqualTo(RootConnectionCount);
        await Assert.That(documentRoot.Connections[0].Id).IsEqualTo(AutomaticConnectionId);
        await Assert.That(documentRoot.Connections[0].Target).IsSameReferenceAs(documentRoot);
        await Assert.That(documentRoot.Connections[1].Id).IsEqualTo(SampleConnectionId);
        await Assert.That(documentRoot.Connections[1].Target).IsSameReferenceAs(localRoot.Child);
        await Assert.That(localRoot.Connections.Count).IsEqualTo(NoConnectionCount);
    }

    /// <summary>Ignores the directive when the logical root does not implement IComponentConnector.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootWithoutConnectorTreatsConnectionIdAsNoOp()
    {
        using var writer = new XamlObjectWriter(new());
        var rootType = writer.SchemaContext.GetXamlType(typeof(PlainRoot));
        writer.WriteStartObject(rootType);
        WriteConnectionId(writer, "42");
        writer.WriteEndObject();

        await Assert.That(writer.Result).IsTypeOf<PlainRoot>();
    }

    /// <summary>Wraps noncritical connector errors while preserving the callback exception.</summary>
    /// <param name="skipDuplicatePropertyCheck">Whether to skip duplicate-property validation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NoncriticalConnectionFailureIsWrapped(bool skipDuplicatePropertyCheck)
    {
        var failure = new InvalidOperationException("Connection rejected");
        var root = new ConnectorRoot { ConnectionFailure = failure };
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            SkipDuplicatePropertyCheck = skipDuplicatePropertyCheck,
        });
        var rootType = writer.SchemaContext.GetXamlType(typeof(ConnectorRoot));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(XamlLanguage.ConnectionId);
        writer.WriteValue(SampleConnectionId);
        var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();

        await Assert.That(exception!.Message).Contains("Set connectionId threw an exception.");
        await Assert.That(exception.InnerException).IsSameReferenceAs(failure);
        await Assert.That(root.Connections.Count).IsEqualTo(RootConnectionCount);
        var retry = await Assert.That(() => writer.WriteEndMember()).Throws<XamlDuplicateMemberException>();
        await Assert.That(retry).IsTypeOf<XamlDuplicateMemberException>();
        await Assert.That(root.Connections.Count).IsEqualTo(RootConnectionCount);
        writer.Clear();
    }

    /// <summary>Allows critical callback failures to propagate as the original exception.</summary>
    /// <param name="securityFailure">Whether to use a security exception instead of a null-reference exception.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CriticalConnectionFailurePropagates(bool securityFailure)
    {
        Exception failure = securityFailure
            ? new SecurityException("Critical connection")
            : await CreateNullReferenceFailure();
        var root = new ConnectorRoot { ConnectionFailure = failure };
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = root });
        var rootType = writer.SchemaContext.GetXamlType(typeof(ConnectorRoot));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(XamlLanguage.ConnectionId);
        writer.WriteValue(SampleConnectionId);
        Exception? actual = securityFailure
            ? await Assert.That(() => writer.WriteEndMember()).Throws<SecurityException>()
            : await Assert.That(() => writer.WriteEndMember()).Throws<NullReferenceException>();

        await Assert.That(actual).IsSameReferenceAs(failure);
        await Assert.That(root.Connections.Count).IsEqualTo(RootConnectionCount);
        writer.Clear();
    }

    /// <summary>Rejects malformed textual identifiers through the directive's Int32 converter.</summary>
    /// <param name="skipDuplicatePropertyCheck">Whether to skip duplicate-property validation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidConnectionIdValueReportsConversionFailure(bool skipDuplicatePropertyCheck)
    {
        var root = new ConnectorRoot();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            SkipDuplicatePropertyCheck = skipDuplicatePropertyCheck,
        });
        var rootType = writer.SchemaContext.GetXamlType(typeof(ConnectorRoot));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(XamlLanguage.ConnectionId);
        writer.WriteValue("not-an-integer");
        Exception? exception = null;
        Exception? retry = null;
        try
        {
            try
            {
                writer.WriteEndMember();
            }
            catch (Exception error)
            {
                exception = error;
            }

            try
            {
                writer.WriteEndMember();
            }
            catch (Exception error)
            {
                retry = error;
            }
        }
        finally
        {
            writer.Clear();
        }

        await Assert.That(exception).IsTypeOf<XamlObjectWriterException>();
        await Assert.That(exception!.InnerException).IsTypeOf<ArgumentException>();
        await Assert.That(exception.InnerException!.InnerException).IsTypeOf<FormatException>();
        await Assert.That(retry).IsTypeOf<XamlObjectWriterException>();
        await Assert.That(retry!.InnerException).IsTypeOf<ArgumentException>();
        await Assert.That(retry.InnerException!.InnerException).IsTypeOf<FormatException>();
        await Assert.That(root.Connections.Count).IsEqualTo(1);
    }

    /// <summary>Preserves the native cast failure for values not supported by the directive converter.</summary>
    /// <param name="skipDuplicatePropertyCheck">Whether to skip duplicate-property validation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnsupportedConnectionIdValuePropagatesInvalidCast(bool skipDuplicatePropertyCheck)
    {
        var root = new ConnectorRoot();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            SkipDuplicatePropertyCheck = skipDuplicatePropertyCheck,
        });
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ConnectorRoot)));
        writer.WriteStartMember(XamlLanguage.ConnectionId);
        writer.WriteValue(UnsupportedConnectionId);
        var exception = await Assert.That(() => writer.WriteEndMember()).Throws<InvalidCastException>();

        await Assert.That(exception).IsTypeOf<InvalidCastException>();
        var retry = await Assert.That(() => writer.WriteEndMember()).Throws<XamlDuplicateMemberException>();
        await Assert.That(retry).IsTypeOf<XamlDuplicateMemberException>();
        await Assert.That(root.Connections.Count).IsEqualTo(1);
        writer.Clear();
    }

    /// <summary>Preserves the native null failure while converting a connection identifier.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullConnectionIdValuePropagatesNullReference()
    {
        var root = new ConnectorRoot();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = root });
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ConnectorRoot)));
        writer.WriteStartMember(XamlLanguage.ConnectionId);
        writer.WriteValue(null!);
        var exception = await Assert.That(() => writer.WriteEndMember()).Throws<NullReferenceException>();

        await Assert.That(exception).IsTypeOf<NullReferenceException>();
        var retry = await Assert.That(() => writer.WriteEndMember()).Throws<XamlDuplicateMemberException>();
        await Assert.That(retry).IsTypeOf<XamlDuplicateMemberException>();
        await Assert.That(root.Connections.Count).IsEqualTo(1);
        writer.Clear();
    }

    /// <summary>Writes a ConnectionId member through the public XamlObjectWriter node API.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="value">The identifier value.</param>
    private static void WriteConnectionId(XamlObjectWriter writer, object value)
    {
        writer.WriteStartMember(XamlLanguage.ConnectionId);
        writer.WriteValue(value);
        writer.WriteEndMember();
    }

    /// <summary>Captures a runtime null-reference failure for critical-exception parity coverage.</summary>
    /// <returns>The exact null-reference exception instance.</returns>
    private static async Task<NullReferenceException> CreateNullReferenceFailure()
    {
        object? missing = null;
        return (await Assert.That(() => missing!.ToString()).Throws<NullReferenceException>())!;
    }

    /// <summary>Records the generated component connection calls for an individual writer instance.</summary>
    public sealed class ConnectorRoot : IComponentConnector
    {
        /// <summary>Gets the recorded connection callbacks.</summary>
        public List<(int Id, object Target)> Connections { get; } = [];

        /// <summary>Gets the observed callback and alias-setter order.</summary>
        public List<string> Events { get; } = [];

        /// <summary>Gets or sets the value assigned through the custom ConnectionId alias.</summary>
        public object? ConnectionAlias
        {
            get;
            set
            {
                field = value;
                Events.Add($"Alias:{value?.GetType().Name}:{value}");
            }
        }

        /// <summary>Gets or sets the captured child writer factory extension result.</summary>
        public IXamlObjectWriterFactory? CapturedFactory { get; set; }

        /// <summary>Gets or sets the string populated by the factory-capturing markup extension.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional callback failure.</summary>
        public Exception? ConnectionFailure { get; set; }

        /// <summary>Gets or sets the nested target object.</summary>
        public ConnectionTarget? Child { get; set; }

        /// <summary>Initializes the component.</summary>
        public void InitializeComponent()
        {
        }

        /// <summary>Records a connection and optionally throws a configured failure for nonzero IDs.</summary>
        /// <param name="connectionId">The generated identifier.</param>
        /// <param name="target">The current object being connected.</param>
        public void Connect(int connectionId, object target)
        {
            Connections.Add((connectionId, target));
            Events.Add($"Connect:{connectionId}");
            if (connectionId == AutomaticConnectionId || ConnectionFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }
    }

    /// <summary>Provides an ordinary nested target object.</summary>
    public sealed class ConnectionTarget
    {
        /// <summary>Gets or sets a marker value.</summary>
        public string Marker { get; set; } = string.Empty;
    }

    /// <summary>Provides a root that has no component connector.</summary>
    public sealed class PlainRoot
    {
        /// <summary>Gets or sets a marker value.</summary>
        public string Marker { get; set; } = string.Empty;
    }

    /// <summary>Captures a child writer factory from the current document root's XAML services.</summary>
    public sealed class CaptureWriterFactoryExtension : MarkupExtension
    {
        /// <summary>Gets the writer factory captured from the active XAML value context.</summary>
        public IXamlObjectWriterFactory? Factory { get; private set; }

        /// <summary>Captures the child writer factory and exposes it on the document root.</summary>
        /// <param name="serviceProvider">The XAML value services for this extension.</param>
        /// <returns>A string value for the root label.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            Factory = (IXamlObjectWriterFactory?)serviceProvider.GetService(typeof(IXamlObjectWriterFactory));
            ((ConnectorRoot)((IRootObjectProvider)serviceProvider.GetService(typeof(IRootObjectProvider))!).RootObject).CapturedFactory = Factory;
            return "captured";
        }
    }

    /// <summary>Exposes the ConnectionId directive through an object-valued alias for conversion-order checks.</summary>
    private sealed class ConnectionAliasType : XamlType
    {
        /// <summary>Initializes a new instance of the <see cref="ConnectionAliasType"/> class.</summary>
        /// <param name="schemaContext">The owning XAML schema context.</param>
        public ConnectionAliasType(XamlSchemaContext schemaContext)
            : base(typeof(ConnectorRoot), schemaContext)
        {
        }

        /// <inheritdoc />
        protected override XamlMember LookupAliasedProperty(XamlDirective directive) =>
            directive == XamlLanguage.ConnectionId
                ? GetMember(nameof(ConnectorRoot.ConnectionAlias))
                : base.LookupAliasedProperty(directive);
    }
}
