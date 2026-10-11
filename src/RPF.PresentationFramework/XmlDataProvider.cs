// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/XmlDataProvider.cs.
using System.Diagnostics;
using System.IO.Packaging;
using System.Net;
using System.Threading;
using System.Windows.Markup;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using System.Xml.XPath;

namespace System.Windows.Data;

#nullable disable

/// <summary>Supplies an XML document, or the nodes an XPath query selects from it, as the data of a binding source.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
[ContentProperty("XmlSerializer")]
public class XmlDataProvider : DataSourceProvider, IUriContext
{
    /// <summary>The XPath query that selects the document node.</summary>
    private const string DocumentXPath = "/";

    /// <summary>The trace event identifier of an XPath query that failed.</summary>
    private const int SelectNodesFailedEventId = 1;

    /// <summary>The trace event identifier of an inline document that failed to load.</summary>
    private const int InlineDocumentFailedEventId = 2;

    /// <summary>The trace event identifier of a source document that failed to load.</summary>
    private const int SourceDocumentFailedEventId = 3;

    /// <summary>Holds no nodes, which is what an empty document or an invalid query selects.</summary>
    private static readonly XmlNodeList NoNodes = new XmlDocument().CreateDocumentFragment().ChildNodes;

    /// <summary>Serializes the inline document, created on first use.</summary>
    private IXmlSerializable _xmlSerializer;

    /// <summary>Stores the active document: the document that was set, loaded from the source, or read inline.</summary>
    private XmlDocument _document;

    /// <summary>Stores the document that the user assigned.</summary>
    private XmlDocument _domSetDocument;

    /// <summary>Stores a copy of the inline document, which a refresh uses.</summary>
    private XmlDocument _savedDocument;

    /// <summary>Stores the location the document is loaded from.</summary>
    private Uri _source;

    /// <summary>Stores the XPath query that selects the data.</summary>
    private string _xpathExpression = string.Empty;

    /// <summary>Stores the namespaces that the XPath query uses.</summary>
    private XmlNamespaceManager _namespaceManager;

    /// <summary>Stores whether the query runs on a thread-pool thread.</summary>
    private bool _isAsynchronous = true;

    /// <summary>Stores whether an inline document can still be read.</summary>
    private bool _tryInlineDoc = true;

    /// <summary>Stores whether initialization is ending, when the inline document has already been published.</summary>
    private bool _inEndInit;

    /// <summary>Stores the base URI that a relative <see cref="Source"/> is resolved against.</summary>
    private Uri _baseUri;

    /// <summary>Tracks the document and collection currently observing DOM changes.</summary>
    private XmlDataProviderLiveResult _liveResult;

    /// <summary>Identifies the current query and invalidates retired asynchronous completions.</summary>
    private int _queryVersion;

    /// <summary>Gets or sets the XML document that the provider uses.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XmlDocument Document
    {
        get => _document;
        set => AssignDocument(value);
    }

    /// <summary>Gets or sets a value that indicates whether the query runs asynchronously.</summary>
    [DefaultValue(true)]
    public bool IsAsynchronous
    {
        get => _isAsynchronous;
        set => _isAsynchronous = value;
    }

    /// <summary>Gets or sets the location the document is loaded from.</summary>
    public Uri Source
    {
        get => _source;
        set
        {
            if (_domSetDocument is null && _source == value)
            {
                return;
            }

            DetachLiveResult();
            _domSetDocument = null;
            _source = value;
            OnPropertyChanged(new(nameof(Source)));
            RefreshUnlessDeferred();
        }
    }

    /// <summary>Gets or sets the namespaces that the XPath query uses.</summary>
    [DefaultValue(null)]
    public XmlNamespaceManager XmlNamespaceManager
    {
        get => _namespaceManager;
        set
        {
            if (ReferenceEquals(_namespaceManager, value))
            {
                return;
            }

            _namespaceManager = value;
            OnPropertyChanged(new(nameof(XmlNamespaceManager)));
            RefreshUnlessDeferred();
        }
    }

    /// <summary>Gets the serializer for the inline document that the provider holds.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public IXmlSerializable XmlSerializer => _xmlSerializer ??= new XmlIslandSerializer(this);

    /// <summary>Gets or sets the XPath query that selects the data from the document.</summary>
    [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
    public string XPath
    {
        get => _xpathExpression;
        set
        {
            if (_xpathExpression == value)
            {
                return;
            }

            _xpathExpression = value;
            OnPropertyChanged(new(nameof(XPath)));
            RefreshUnlessDeferred();
        }
    }

    /// <summary>Gets or sets the base URI that the XAML parser provides.</summary>
    protected virtual Uri BaseUri
    {
        get => _baseUri;
        set => _baseUri = value;
    }

    /// <summary>Gets or sets the base URI that the XAML parser provides.</summary>
    Uri IUriContext.BaseUri
    {
        get => BaseUri;
        set => BaseUri = value;
    }

    /// <summary>Gets a value indicating whether a document is held that the provider serializes.</summary>
    private bool CanSerializeDocument => (_tryInlineDoc || _savedDocument is not null || _domSetDocument is not null) && _document is not null;

    /// <summary>Determines whether the source should be serialized.</summary>
    /// <returns>Whether a source is set and no document was assigned.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeSource() => _domSetDocument is null && _source is not null;

    /// <summary>Determines whether the XML serializer should be serialized.</summary>
    /// <returns>Whether a document is held.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeXmlSerializer() => CanSerializeDocument;

    /// <summary>Determines whether the XPath query should be serialized.</summary>
    /// <returns>Whether an XPath query is set.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeXPath() => !string.IsNullOrEmpty(_xpathExpression);

    /// <summary>Ends initialization without querying the inline document again.</summary>
    protected override void EndInit()
    {
        try
        {
            _inEndInit = true;
            base.EndInit();
        }
        finally
        {
            _inEndInit = false;
        }
    }

    /// <summary>Starts the query with the current settings.</summary>
    protected override void BeginQuery()
    {
        DetachLiveResult();
        if (_source is not null)
        {
            DiscardInline();
            LoadFromSource();
            return;
        }

        XmlDocument document;
        if (_domSetDocument is not null)
        {
            DiscardInline();
            document = _domSetDocument;
        }
        else
        {
            if (_inEndInit)
            {
                return;
            }

            document = _savedDocument;
        }

        if (document is null && Data is null)
        {
            return;
        }

        Start(new(document, null, _xpathExpression, _namespaceManager, _queryVersion), document is not null && _isAsynchronous);
    }

    /// <summary>Determines whether an exception must not be turned into a query error.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>Whether the exception is critical.</returns>
    private static bool IsCritical(Exception exception) =>
        exception is NullReferenceException or OutOfMemoryException or StackOverflowException or AccessViolationException
            or System.Runtime.InteropServices.SEHException;

    /// <summary>Writes an error to the data binding trace source.</summary>
    /// <param name="eventId">The identifier of the event.</param>
    /// <param name="message">The message.</param>
    private static void TraceError(int eventId, string message) =>
        PresentationTraceSources.DataBindingSource.TraceEvent(TraceEventType.Error, eventId, message);

    /// <summary>Runs a query and publishes its result through the provider.</summary>
    /// <param name="state">The provider and the settings captured when the query started.</param>
    private static void PublishQuery((XmlDataProvider Provider, XmlQuery Query) state)
    {
        var result = Execute(state.Query);
        if (state.Query.Version != Volatile.Read(ref state.Provider._queryVersion) || state.Provider.Dispatcher.HasShutdownStarted)
        {
            return;
        }

        if (!state.Provider.Dispatcher.CheckAccess())
        {
            try
            {
                _ = state.Provider.Dispatcher.BeginInvoke(() => state.Provider.PublishResult(result, state.Query));
            }
            catch (InvalidOperationException) when (state.Provider.Dispatcher.HasShutdownStarted)
            {
                // A completed background query has no publication target after dispatcher shutdown.
            }

            return;
        }

        state.Provider.PublishResult(result, state.Query);
    }

    /// <summary>Adopts the document that a query used and starts observing it.</summary>
    /// <param name="state">The provider, the query result and the query.</param>
    /// <returns>Always null.</returns>
    private static object AdoptDocument(object state)
    {
        var (provider, result, query) = ((XmlDataProvider, QueryResult, XmlQuery))state;
        var document = result.Error is null ? result.Loaded ?? query.Document : null;
        provider.ChangeDocument(document);
        if (result.Data is not XmlDataProviderLiveResult liveResult || document is null)
        {
            return null;
        }

        provider._liveResult = liveResult;
        liveResult.Start(document, query.XPath, query.NamespaceManager);
        return null;
    }

    /// <summary>Loads the document from the request when there is one, then selects the data.</summary>
    /// <param name="query">The settings captured when the query started.</param>
    /// <returns>The query result.</returns>
    private static QueryResult Execute(XmlQuery query)
    {
        try
        {
            XmlDocument loaded = null;
            var document = query.Document;
            if (query.Request is not null)
            {
                loaded = LoadDocument(query.Request);
                document = loaded;
            }

            return document is null
                ? new(null, null, null)
                : new(new XmlDataProviderLiveResult(SelectNodes(document, query.XPath, query.NamespaceManager)), null, loaded);
        }
        catch (Exception exception) when (!IsCritical(exception))
        {
            TraceError(SourceDocumentFailedEventId, $"Cannot load the XML document of the data provider: {exception.Message}");
            return new(null, exception, null);
        }
    }

    /// <summary>Reads the document that a request returns.</summary>
    /// <param name="request">The request for the source.</param>
    /// <returns>The document.</returns>
    private static XmlDocument LoadDocument(WebRequest request)
    {
        var document = new XmlDocument();
        using var response = request.GetResponse();
        using var stream = response.GetResponseStream();
        document.Load(stream);
        return document;
    }

    /// <summary>Selects the nodes of the document, as WPF does: an invalid query selects nothing.</summary>
    /// <param name="document">The document.</param>
    /// <param name="xpath">The XPath query, or null or empty for the document node.</param>
    /// <param name="namespaces">The namespaces of the query, or null.</param>
    /// <returns>The nodes, or none when the document is empty or the query is invalid.</returns>
    private static XmlNodeList SelectNodes(XmlDocument document, string xpath, XmlNamespaceManager namespaces)
    {
        if (document.DocumentElement is null)
        {
            return NoNodes;
        }

        var expression = string.IsNullOrEmpty(xpath) ? DocumentXPath : xpath;
        try
        {
            return namespaces is null ? document.SelectNodes(expression) : document.SelectNodes(expression, namespaces);
        }
        catch (XPathException exception)
        {
            TraceError(SelectNodesFailedEventId, $"Cannot select nodes with XPath '{expression}': {exception.Message}");
            return NoNodes;
        }
    }

    /// <summary>Assigns the document, which replaces the source and is returned at once.</summary>
    /// <param name="value">The document.</param>
    private void AssignDocument(XmlDocument value)
    {
        if (_domSetDocument is not null && _source is null && ReferenceEquals(_document, value))
        {
            return;
        }

        DetachLiveResult();
        _domSetDocument = value;
        _source = null;
        OnPropertyChanged(new(nameof(Source)));
        ChangeDocument(value);
        RefreshUnlessDeferred();
    }

    /// <summary>Writes the document when one is held.</summary>
    /// <param name="writer">The writer.</param>
    private void WriteDocument(XmlWriter writer)
    {
        if (!CanSerializeDocument)
        {
            return;
        }

        _document.Save(writer);
    }

    /// <summary>Refreshes the provider unless the refresh is deferred.</summary>
    private void RefreshUnlessDeferred()
    {
        if (IsRefreshDeferred)
        {
            return;
        }

        Refresh();
    }

    /// <summary>Runs a query, on a thread-pool thread when requested.</summary>
    /// <param name="query">The settings captured when the query started.</param>
    /// <param name="onThreadPool">Whether to run the query on a thread-pool thread.</param>
    private void Start(XmlQuery query, bool onThreadPool)
    {
        if (onThreadPool)
        {
            _ = ThreadPool.QueueUserWorkItem(PublishQuery, (this, query), false);
            return;
        }

        PublishQuery((this, query));
    }

    /// <summary>Creates the request for the source, which is resolved against the base URI when relative, then runs the query.</summary>
    private void LoadFromSource()
    {
        var sourceUri = _source;
        if (!sourceUri.IsAbsoluteUri)
        {
            sourceUri = new(_baseUri ?? BaseUriHelper.BaseUri, sourceUri);
        }

        var request = PackWebRequestFactory.CreateWebRequest(sourceUri);
        Start(new(null, request, _xpathExpression, _namespaceManager, _queryVersion), _isAsynchronous);
    }

    /// <summary>Publishes only the completion belonging to the current query settings.</summary>
    /// <param name="result">The completed selection.</param>
    /// <param name="query">The settings captured by the query.</param>
    private void PublishResult(QueryResult result, XmlQuery query)
    {
        if (query.Version != _queryVersion)
        {
            return;
        }

        OnQueryFinished(result.Data, result.Error, AdoptDocument, (this, result, query));
    }

    /// <summary>Makes a document the active one, and raises the change notification when it differs.</summary>
    /// <param name="document">The document.</param>
    private void ChangeDocument(XmlDocument document)
    {
        if (ReferenceEquals(_document, document))
        {
            return;
        }

        _document = document;
        OnPropertyChanged(new(nameof(Document)));
    }

    /// <summary>Stops reading an inline document, because a source or a document was assigned.</summary>
    private void DiscardInline()
    {
        _tryInlineDoc = false;
        _savedDocument = null;
    }

    /// <summary>Reads the inline XML of the XAML parser, saves a copy of it and publishes the nodes that the XPath query selects.</summary>
    /// <param name="xmlReader">The reader positioned at the inline XML.</param>
    private void ParseInline(XmlReader xmlReader)
    {
        if (_source is not null || _domSetDocument is not null || !_tryInlineDoc)
        {
            return;
        }

        XmlDocument document = null;
        Exception error = null;
        try
        {
            document = new();
            _ = document.AppendChild(document.ReadNode(xmlReader));
            _savedDocument = (XmlDocument)document.Clone();
            ChangeDocument(document);
        }
        catch (XmlException exception)
        {
            TraceError(InlineDocumentFailedEventId, $"Cannot read the inline XML of the data provider: {exception.Message}");
            error = exception;
        }

        if (error is not null)
        {
            QueryResult failure = new(null, error, null);
            XmlQuery failedQuery = new(null, null, null, null, _queryVersion);
            OnQueryFinished(null, error, AdoptDocument, (this, failure, failedQuery));
            return;
        }

        DetachLiveResult();
        Start(new(document, null, _xpathExpression, _namespaceManager, _queryVersion), _isAsynchronous);
    }

    /// <summary>Retires the observation of the current selection and the queries that are still running.</summary>
    private void DetachLiveResult()
    {
        ++_queryVersion;
        _liveResult?.Stop();
        _liveResult = null;
    }

    /// <summary>Carries the outcome of one query.</summary>
    /// <param name="Data">The value the query produced.</param>
    /// <param name="Error">The failure, or null.</param>
    /// <param name="Loaded">The document the query loaded from the source, or null.</param>
    private readonly record struct QueryResult(object Data, Exception Error, XmlDocument Loaded);

    /// <summary>Reads and writes the inline document.</summary>
    /// <param name="host">The provider that holds the document.</param>
    private sealed class XmlIslandSerializer(XmlDataProvider host) : IXmlSerializable
    {
        /// <summary>Returns no schema, because the document carries its own.</summary>
        /// <returns>Null.</returns>
        public XmlSchema GetSchema() => null;

        /// <summary>Reads the current element as the inline document.</summary>
        /// <param name="reader">The reader positioned at the element.</param>
        public void ReadXml(XmlReader reader) => host.ParseInline(reader);

        /// <summary>Writes the document.</summary>
        /// <param name="writer">The writer.</param>
        public void WriteXml(XmlWriter writer) => host.WriteDocument(writer);
    }

    /// <summary>Captures the settings of one query.</summary>
    /// <param name="Document">The document to query when no request is set.</param>
    /// <param name="Request">The request for the source document, or null.</param>
    /// <param name="XPath">The XPath query.</param>
    /// <param name="NamespaceManager">The namespaces that the query uses.</param>
    /// <param name="Version">The generation identifying the active query.</param>
    private sealed record XmlQuery(XmlDocument Document, WebRequest Request, string XPath, XmlNamespaceManager NamespaceManager, int Version);
}

#nullable restore
