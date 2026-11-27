// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/XamlReader.cs (LoadAsync, HandleAsyncQueueItem, CancelAsync).
#nullable disable annotations
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Threading;
using System.Xaml;
using System.Xml;

namespace System.Windows.Markup;

/// <summary>Provides WPF-specific entry points for loading XAML node readers.</summary>
[SuppressMessage("Naming", "RCS1047", Justification = "WPF exposes LoadAsync and CancelAsync with these exact names.")]
[SuppressMessage("Naming", "SST1321", Justification = "WPF exposes LoadAsync and CancelAsync with these exact names.")]
public partial class XamlReader
{
    /// <summary>The namespace of the XAML language directives.</summary>
    private const string XamlLanguageNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The longest time in milliseconds that one dispatcher work item loads nodes before it yields.</summary>
    private const int AsyncLoopTimeout = 200;

    /// <summary>The state of the load that is in progress, or null.</summary>
    private WpfXamlLoaderState _asyncState;

    /// <summary>The XML reader of the load that is in progress, closed when the load completes.</summary>
    private XmlReader _asyncXml;

    /// <summary>The base URI that is used to rewrap exceptions of the load that is in progress.</summary>
    private Uri _asyncBaseUri;

    /// <summary>The exception that stopped the load, reported by <see cref="LoadCompleted"/>.</summary>
    private Exception _parseException;

    /// <summary>Whether <see cref="CancelAsync"/> was called, which stops the load at its next work item.</summary>
    private bool _parseCancelled;

    /// <summary>The number of nodes one work item loads at most, or -1 for the time limit only.</summary>
    private int _maxAsyncRecords = -1;

    /// <summary>The directive that selects asynchronous loading, looked up in the schema of the load.</summary>
    private XamlMember _modeProperty;

    /// <summary>The directive that limits the nodes of a work item.</summary>
    private XamlMember _recordsProperty;

    /// <summary>Whether the reader is inside the mode directive.</summary>
    private bool _inMode;

    /// <summary>Whether the reader is inside the records directive.</summary>
    private bool _inRecords;

    /// <summary>Raised when an asynchronous load completes or is canceled.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes AsyncCompletedEventHandler.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes AsyncCompletedEventHandler.")]
    public event AsyncCompletedEventHandler LoadCompleted;

    /// <summary>Loads XAML from a stream and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(Stream stream) => LoadAsync(stream, null, false);

    /// <summary>Loads XAML from a stream, optionally restricted, and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <param name="useRestrictiveXamlReader">Whether to block types outside the safe allow list.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(Stream stream, bool useRestrictiveXamlReader) => LoadAsync(stream, null, useRestrictiveXamlReader);

    /// <summary>Loads XAML from an XML reader and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="reader">The XML reader containing XAML.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(XmlReader reader) => LoadAsync(reader, false);

    /// <summary>Loads XAML from an XML reader, optionally restricted, and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="reader">The XML reader containing XAML.</param>
    /// <param name="useRestrictiveXamlReader">Whether to block types outside the safe allow list.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(XmlReader reader, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return LoadAsyncCore(reader, new(), useRestrictiveXamlReader);
    }

    /// <summary>Loads XAML from a stream using parser context information and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <param name="parserContext">The parser context, or null to use defaults.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(Stream stream, ParserContext parserContext) => LoadAsync(stream, parserContext, false);

    /// <summary>Loads XAML from a stream using parser context information, optionally restricted, and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <param name="parserContext">The parser context, or null to use defaults.</param>
    /// <param name="useRestrictiveXamlReader">Whether to block types outside the safe allow list.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(Stream stream, ParserContext parserContext, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(stream);
        parserContext ??= new();
        return LoadAsyncCore(XmlReader.Create(stream, null, parserContext), parserContext, useRestrictiveXamlReader);
    }

    /// <summary>Cancels the asynchronous load. The cancellation is itself asynchronous: some content can still be loaded before the next work item stops the load.</summary>
    public void CancelAsync() => _parseCancelled = true;

    /// <summary>Gives the root object the base URI and the namespace maps that a synchronous load gives it.</summary>
    /// <param name="root">The root object.</param>
    /// <param name="baseUri">The base URI of the document.</param>
    /// <param name="schemaContext">The schema context of the load.</param>
    private static void ApplyRootMetadata(object root, Uri baseUri, XamlSchemaContext schemaContext)
    {
        if (root is Application application)
        {
            application.ApplicationMarkupBaseUri = GetApplicationBaseUri(baseUri);
        }

        if (root is not DependencyObject dependencyObject)
        {
            return;
        }

        if (!string.IsNullOrEmpty(baseUri.ToString()))
        {
            dependencyObject.SetValue(Navigation.BaseUriHelper.BaseUriProperty, baseUri);
        }

        WpfXamlLoader.EnsureXmlNamespaceMaps(root, schemaContext);
    }

    /// <summary>Loads nodes until the root object exists and the document asks for asynchronous loading, or until the end; the rest is loaded in work items.</summary>
    /// <param name="reader">The XML reader containing XAML.</param>
    /// <param name="parserContext">The parser context.</param>
    /// <param name="restrictive">Whether to filter types through the restrictive allow list.</param>
    /// <returns>The root object.</returns>
    private object LoadAsyncCore(XmlReader reader, ParserContext parserContext, bool restrictive)
    {
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        if (parserContext.BaseUri is null || string.IsNullOrEmpty(parserContext.BaseUri.ToString()))
        {
            parserContext.BaseUri = string.IsNullOrEmpty(reader.BaseURI) ? Navigation.BaseUriHelper.PackAppBaseUri : new(reader.BaseURI);
        }

        XamlXmlReaderSettings settings = new() { IgnoreUidsOnPropertyElements = true, BaseUri = parserContext.BaseUri, ProvideLineInfo = true };
        XamlSchemaContext schemaContext = parserContext.XamlTypeMapper?.SchemaContext ?? GetWpfSchemaContext();
        XamlXmlReader xamlReader = new(reader, schemaContext, settings);
        System.Xaml.XamlReader nodes = restrictive ? RestrictiveXamlNodeReader.Create(xamlReader) : xamlReader;
        _asyncXml = reader;
        _asyncBaseUri = parserContext.BaseUri;
        _parseException = null;
        _parseCancelled = false;
        _maxAsyncRecords = -1;
        _asyncState = new(nodes, null, parserContext.SkipJournaledProperties, restrictive);
        var root = LoadUntilAsynchronous();
        if (nodes.IsEof)
        {
            FinishAsyncLoad();
        }
        else
        {
            PostAsyncWorkItem();
        }

        ApplyRootMetadata(root, parserContext.BaseUri, schemaContext);
        return root;
    }

    /// <summary>Loads nodes on the calling thread until the document is read to its end or, when it sets <c>x:SynchronousMode="Async"</c>, until the root object exists.</summary>
    /// <returns>The root object.</returns>
    private object LoadUntilAsynchronous()
    {
        var state = _asyncState;
        var context = state.Reader.SchemaContext;
        _modeProperty = context.GetXamlDirective(XamlLanguageNamespace, "SynchronousMode");
        _recordsProperty = context.GetXamlDirective(XamlLanguageNamespace, "AsyncRecords");
        _inMode = false;
        _inRecords = false;
        var asynchronous = false;
        try
        {
            while (!state.Reader.IsEof)
            {
                if (!state.ReadAndTransformOneNode())
                {
                    break;
                }

                asynchronous |= ScanDirectives(state.Reader, _modeProperty, _recordsProperty, ref _inMode, ref _inRecords);
                if (asynchronous && state.RootInstance is not null)
                {
                    break;
                }
            }
        }
        catch (Exception exception) when (!PresentationXamlErrors.IsCritical(exception) && PresentationXamlErrors.ShouldRewrap(exception, _asyncBaseUri))
        {
            throw PresentationXamlErrors.Wrap(exception, state.LineInfo, _asyncBaseUri);
        }

        return state.RootInstance;
    }

    /// <summary>Follows the <c>x:SynchronousMode</c> and <c>x:AsyncRecords</c> directives of the node the reader is at.</summary>
    /// <param name="reader">The node reader.</param>
    /// <param name="modeProperty">The directive that selects asynchronous loading.</param>
    /// <param name="recordsProperty">The directive that limits the nodes of a work item.</param>
    /// <param name="inMode">Whether the reader is inside the mode directive.</param>
    /// <param name="inRecords">Whether the reader is inside the records directive.</param>
    /// <returns>Whether the node asks for asynchronous loading.</returns>
    private bool ScanDirectives(System.Xaml.XamlReader reader, XamlMember modeProperty, XamlMember recordsProperty, ref bool inMode, ref bool inRecords)
    {
        if (reader.NodeType == XamlNodeType.StartMember)
        {
            inMode = reader.Member == modeProperty;
            inRecords = reader.Member == recordsProperty;
            return false;
        }

        if (reader.NodeType == XamlNodeType.EndMember)
        {
            inMode = false;
            inRecords = false;
            return false;
        }

        if (reader.NodeType != XamlNodeType.Value)
        {
            return false;
        }

        ReadRecordCount(reader, inRecords);
        return inMode && reader.Value as string == "Async";
    }

    /// <summary>Takes the number of records that one work item loads from the <c>x:AsyncRecords</c> value.</summary>
    /// <param name="reader">The node reader at a value node.</param>
    /// <param name="inRecords">Whether the reader is inside the member that sets the number.</param>
    private void ReadRecordCount(System.Xaml.XamlReader reader, bool inRecords)
    {
        if (!inRecords)
        {
            return;
        }

        _maxAsyncRecords = reader.Value switch
        {
            int count => count,
            string text => int.Parse(text, Globalization.CultureInfo.InvariantCulture),
            _ => _maxAsyncRecords,
        };
    }

    /// <summary>Queues the next work item of the load at background priority.</summary>
    private void PostAsyncWorkItem() => _ = Dispatcher.CurrentDispatcher.BeginInvoke(RunAsyncWorkItem, DispatcherPriority.Background);

    /// <summary>Loads nodes for a limited time, then queues the next work item or completes the load.</summary>
    private void RunAsyncWorkItem()
    {
        var state = _asyncState;
        if (state is null)
        {
            return;
        }

        try
        {
            LoadTimeSlice(state);
        }
        catch (Exception exception)
        {
            _parseException = PresentationXamlErrors.IsCritical(exception) || !PresentationXamlErrors.ShouldRewrap(exception, _asyncBaseUri)
                ? exception
                : PresentationXamlErrors.Wrap(exception, state.LineInfo, _asyncBaseUri);
        }

        if (_parseException is not null || _parseCancelled || state.Reader.IsEof)
        {
            FinishAsyncLoad();
        }
        else
        {
            PostAsyncWorkItem();
        }
    }

    /// <summary>Loads nodes until the time limit or the record count is reached, the document ends, or the load is canceled.</summary>
    /// <param name="state">The state of the load.</param>
    private void LoadTimeSlice(WpfXamlLoaderState state)
    {
        var start = Environment.TickCount64;
        var remaining = _maxAsyncRecords;
        while (!state.Reader.IsEof && !_parseCancelled)
        {
            if (!state.ReadAndTransformOneNode())
            {
                return;
            }

            var records = _maxAsyncRecords;
            _ = ScanDirectives(state.Reader, _modeProperty, _recordsProperty, ref _inMode, ref _inRecords);
            remaining = records == _maxAsyncRecords ? remaining - 1 : _maxAsyncRecords - 1;
            if (Environment.TickCount64 - start > AsyncLoopTimeout || remaining == 0)
            {
                return;
            }
        }
    }

    /// <summary>Completes the load: closes the writer, releases the readers and raises <see cref="LoadCompleted"/> at normal priority.</summary>
    private void FinishAsyncLoad()
    {
        var state = _asyncState;
        var xml = _asyncXml;
        var failure = _parseException;
        var cancelled = _parseCancelled;
        _asyncState = null;
        _asyncXml = null;
        if (failure is null && !cancelled)
        {
            failure = CloseWriter(state);
        }

        xml?.Close();
        if (LoadCompleted is null)
        {
            return;
        }

        _ = Dispatcher.CurrentDispatcher.BeginInvoke(
            () => LoadCompleted?.Invoke(this, new(failure, cancelled || _parseCancelled, null)),
            DispatcherPriority.Normal);
    }

    /// <summary>Closes the object writer of a load that read its whole document.</summary>
    /// <param name="state">The state of the load.</param>
    /// <returns>The exception that closing threw, or null.</returns>
    private Exception CloseWriter(WpfXamlLoaderState state)
    {
        try
        {
            state?.Writer.Close();
            return null;
        }
        catch (Exception exception) when (!PresentationXamlErrors.IsCritical(exception))
        {
            return PresentationXamlErrors.ShouldRewrap(exception, _asyncBaseUri) ? PresentationXamlErrors.Wrap(exception, state.LineInfo, _asyncBaseUri) : exception;
        }
    }
}
