// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the automatic document-root component connection lifecycle.</summary>
public sealed class XamlRootConnectionParityTests
{
    /// <summary>Root connection preserves identity and the construction or supplied-root lifecycle.</summary>
    /// <param name="supplied">Whether the caller supplies the root instance.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RootConnectionPreservesIdentityAndInitializationOrder(bool supplied)
    {
        var schema = new XamlSchemaContext();
        var existing = supplied ? new ConnectorRoot() : null;
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings
        {
            RootObjectInstance = existing,
            AfterBeginInitHandler = static (_, args) => ((ConnectorRoot)args.Instance).Events.Add("AfterBeginInit"),
        });
        var type = schema.GetXamlType(typeof(ConnectorRoot));
        writer.WriteStartObject(type);
        if (supplied)
        {
            await Assert.That(existing!.ConnectionCount).IsEqualTo(1);
            await Assert.That(string.Join(",", existing.Events)).IsEqualTo("BeginInit,Connect,AfterBeginInit");
            await Assert.That(existing.ConnectionBaseUri).IsNull();
        }

        writer.WriteStartMember(type.GetMember(nameof(ConnectorRoot.Label)));
        writer.WriteValue("assigned");
        writer.WriteEndMember();
        writer.WriteEndObject();
        var root = (ConnectorRoot)writer.Result;
        await Assert.That(root.ConnectionCount).IsEqualTo(1);
        await Assert.That(root.ConnectionId).IsEqualTo(0);
        await Assert.That(root.ConnectionTarget).IsSameReferenceAs(root);
        await Assert.That(string.Join(",", root.Events)).IsEqualTo("BeginInit,Connect,AfterBeginInit,Label,EndInit");
        await Assert.That(root).IsSameReferenceAs(existing ?? root);
    }

    /// <summary>An empty root still receives exactly one automatic connection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyRootConnectsOnce()
    {
        using var writer = new XamlObjectWriter(new());
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ConnectorRoot)));
        writer.WriteEndObject();
        var root = (ConnectorRoot)writer.Result;
        await Assert.That(root.ConnectionCount).IsEqualTo(1);
        await Assert.That(root.ConnectionTarget).IsSameReferenceAs(root);
        await Assert.That(string.Join(",", root.Events)).IsEqualTo("BeginInit,Connect,EndInit");
    }

    /// <summary>A nested connector is initialized without receiving the document-root connection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedConnectorDoesNotReceiveAutomaticRootConnection()
    {
        using var writer = new XamlObjectWriter(new());
        var type = writer.SchemaContext.GetXamlType(typeof(ConnectorRoot));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(ConnectorRoot.Child)));
        writer.WriteStartObject(type);
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        var root = (ConnectorRoot)writer.Result;
        await Assert.That(root.Child).IsNotNull();
        var child = root.Child!;
        await Assert.That(root.ConnectionCount).IsEqualTo(1);
        await Assert.That(child.ConnectionCount).IsEqualTo(0);
        await Assert.That(string.Join(",", child.Events)).IsEqualTo("BeginInit,EndInit");
    }

    /// <summary>The base URI has already been applied when a constructed root connects.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConnectionObservesRootBaseUriBeforeAfterBeginInit()
    {
        const string baseUri = "https://example.test/views/root.xaml";
        Uri? afterBeginUri = null;
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            AfterBeginInitHandler = (_, args) => afterBeginUri = ((ConnectorRoot)args.Instance).BaseUri,
        });
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ConnectorRoot)));
        writer.WriteStartMember(XamlLanguage.Base);
        writer.WriteValue(baseUri);
        writer.WriteEndMember();
        writer.WriteEndObject();
        var root = (ConnectorRoot)writer.Result;
        await Assert.That(root.ConnectionBaseUri?.OriginalString).IsEqualTo(baseUri);
        await Assert.That(afterBeginUri).IsSameReferenceAs(root.ConnectionBaseUri);
        await Assert.That(root.ConnectionBaseUri).IsSameReferenceAs(root.BaseUri);
        await Assert.That(string.Join(",", root.Events)).IsEqualTo("BeginInit,BaseUri,Connect,EndInit");
    }

    /// <summary>A noncritical connection failure retains its original exception in the canonical wrapper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConnectionFailureIsWrappedBeforeAfterBeginInit()
    {
        var failure = new InvalidOperationException("Connection rejected");
        var root = new ConnectorRoot { ConnectionFailure = failure };
        var afterBeginCount = 0;
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            AfterBeginInitHandler = (_, _) => afterBeginCount++,
        });
        var exception = await Assert.That(() => writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ConnectorRoot)))).Throws<XamlObjectWriterException>();
        await Assert.That(exception).IsTypeOf<XamlObjectWriterException>();
        await Assert.That(exception!.Message).Contains("Set connectionId threw an exception.");
        await Assert.That(exception!.InnerException).IsSameReferenceAs(failure);
        await Assert.That(root.ConnectionCount).IsEqualTo(1);
        await Assert.That(afterBeginCount).IsEqualTo(0);
        writer.Clear();
    }

    /// <summary>Critical connector failures propagate as the exact callback exception.</summary>
    /// <param name="securityFailure">Whether to use a security failure instead of a null-reference failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CriticalConnectionFailurePropagates(bool securityFailure)
    {
        Exception failure = securityFailure ? new System.Security.SecurityException("Critical connection") : (await CreateNullReferenceFailure())!;
        var root = new ConnectorRoot { ConnectionFailure = failure };
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = root });
        Exception? exception = securityFailure
            ? await Assert.That(() => writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ConnectorRoot)))).Throws<System.Security.SecurityException>()
            : await Assert.That(() => writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ConnectorRoot)))).Throws<NullReferenceException>();
        await Assert.That(exception).IsSameReferenceAs(failure);
        await Assert.That(string.Join(",", root.Events)).IsEqualTo("BeginInit,Connect");
        writer.Clear();
    }

    /// <summary>A saved-context local root is not the inherited document root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SavedContextLocalRootDoesNotReceiveDocumentRootConnection()
    {
        using var parent = new XamlObjectWriter(new());
        var rootType = parent.SchemaContext.GetXamlType(typeof(ConnectorRoot));
        parent.WriteStartObject(rootType);
        parent.WriteStartMember(rootType.GetMember(nameof(ConnectorRoot.Label)));
        parent.WriteStartObject(parent.SchemaContext.GetXamlType(typeof(CaptureWriterFactoryExtension)));
        parent.WriteEndObject();
        parent.WriteEndMember();
        parent.WriteEndObject();
        var documentRoot = (ConnectorRoot)parent.Result;
        await Assert.That(documentRoot.CapturedFactory).IsNotNull();
        using var childWriter = documentRoot.CapturedFactory!.GetXamlObjectWriter(new());
        childWriter.WriteStartObject(rootType);
        childWriter.WriteEndObject();
        var localRoot = (ConnectorRoot)childWriter.Result;
        await Assert.That(localRoot).IsNotSameReferenceAs(documentRoot);
        await Assert.That(documentRoot.ConnectionCount).IsEqualTo(1);
        await Assert.That(localRoot.ConnectionCount).IsEqualTo(0);
        await Assert.That(string.Join(",", localRoot.Events)).IsEqualTo("BeginInit,EndInit");
    }

    /// <summary>Recursive exception classification preserves the callback's exact outer exception.</summary>
    /// <param name="critical">Whether the innermost failure is critical.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedInvocationFailurePreservesOuterException(bool critical)
    {
        Exception inner = critical ? (await CreateNullReferenceFailure())! : new InvalidOperationException("Noncritical inner failure");
        var failure = new TargetInvocationException(new TargetInvocationException(inner));
        var root = new ConnectorRoot { ConnectionFailure = failure };
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = root });
        if (critical)
        {
            var exception = await Assert.That(() => writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ConnectorRoot)))).Throws<TargetInvocationException>();
            await Assert.That(exception).IsSameReferenceAs(failure);
        }
        else
        {
            var exception = await Assert.That(() => writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ConnectorRoot)))).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsSameReferenceAs(failure);
            await Assert.That(exception!.Message).Contains("Set connectionId threw an exception.");
        }

        await Assert.That(root.ConnectionCount).IsEqualTo(1);
        writer.Clear();
    }

    /// <summary>Captures a real runtime null-reference failure using TUnit assertions.</summary>
    /// <returns>The runtime failure.</returns>
    private static async Task<NullReferenceException?> CreateNullReferenceFailure()
    {
        object? missing = null;
        return await Assert.That(() => missing!.ToString()).Throws<NullReferenceException>();
    }

    /// <summary>Captures the public writer factory from the document's value service context.</summary>
    public sealed class CaptureWriterFactoryExtension : MarkupExtension
    {
        /// <summary>Gets the factory carrying the inherited document context.</summary>
        public IXamlObjectWriterFactory? Factory { get; private set; }

        /// <summary>Captures the factory and supplies a label value.</summary>
        /// <param name="serviceProvider">The current XAML value services.</param>
        /// <returns>The root label value.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            Factory = (IXamlObjectWriterFactory?)serviceProvider.GetService(typeof(IXamlObjectWriterFactory));
            ((ConnectorRoot)((IRootObjectProvider)serviceProvider.GetService(typeof(IRootObjectProvider))!).RootObject).CapturedFactory = Factory;
            return "captured";
        }
    }

    /// <summary>Records document-root connection, URI, member, and initialization events.</summary>
    public sealed class ConnectorRoot : IComponentConnector, ISupportInitialize, IUriContext
    {
        /// <summary>Gets the ordered lifecycle observations.</summary>
        public List<string> Events { get; } = [];

        /// <summary>Gets or sets the saved-context writer factory captured by the markup extension.</summary>
        public IXamlObjectWriterFactory? CapturedFactory { get; set; }

        /// <summary>Gets or sets the nested connector.</summary>
        public ConnectorRoot? Child { get; set; }

        /// <summary>Gets or sets the optional callback failure.</summary>
        public Exception? ConnectionFailure { get; set; }

        /// <summary>Gets the number of connection callbacks.</summary>
        public int ConnectionCount { get; private set; }

        /// <summary>Gets the last connection identifier.</summary>
        public int ConnectionId { get; private set; } = -1;

        /// <summary>Gets the last connection target.</summary>
        public object? ConnectionTarget { get; private set; }

        /// <summary>Gets the URI visible during connection.</summary>
        public Uri? ConnectionBaseUri { get; private set; }

        /// <summary>Gets or sets a member populated after root connection.</summary>
        public string Label
        {
            get;
            set
            {
                field = value;
                Events.Add("Label");
            }
        } = string.Empty;

        /// <summary>Gets or sets the base URI supplied before root connection.</summary>
        public Uri? BaseUri
        {
            get;
            set
            {
                field = value;
                Events.Add("BaseUri");
            }
        }

        /// <summary>Records the beginning of initialization.</summary>
        public void BeginInit() => Events.Add("BeginInit");

        /// <summary>Records the end of initialization.</summary>
        public void EndInit() => Events.Add("EndInit");

        /// <summary>Records the generated component-loading entry point if unexpectedly invoked.</summary>
        public void InitializeComponent() => Events.Add("InitializeComponent");

        /// <summary>Records the connection and optionally throws the configured exception.</summary>
        /// <param name="connectionId">The connection identifier.</param>
        /// <param name="target">The connection target.</param>
        public void Connect(int connectionId, object target)
        {
            ConnectionCount++;
            ConnectionId = connectionId;
            ConnectionTarget = target;
            ConnectionBaseUri = BaseUri;
            Events.Add("Connect");
            if (ConnectionFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }
    }
}
