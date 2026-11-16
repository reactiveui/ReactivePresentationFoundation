// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Threading;
using System.Windows.Markup;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

namespace System.Windows.Data;

#nullable disable

/// <summary>Supplies an XML document, or the nodes an XPath query selects from it, as the data of a binding source.</summary>
[ContentProperty("XmlSerializer")]
public class XmlDataProvider : DataSourceProvider, IUriContext
{
    /// <summary>Serializes the document the provider holds, created on first use.</summary>
    private IXmlSerializable _xmlSerializer;

    /// <summary>Stores the document supplied directly or loaded from <see cref="Source"/>.</summary>
    private XmlDocument _document;

    /// <summary>Stores the location the document is loaded from.</summary>
    private Uri _source;

    /// <summary>Stores the XPath query that selects the data.</summary>
    private string _xpathExpression = string.Empty;

    /// <summary>Stores the namespaces that the XPath query uses.</summary>
    private XmlNamespaceManager _namespaceManager;

    /// <summary>Stores whether the query runs on a thread-pool thread.</summary>
    private bool _isAsynchronous = true;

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
        set
        {
            if (ReferenceEquals(_document, value) && _source is null)
            {
                return;
            }

            DetachLiveResult();
            _document = value;
            _source = null;
            OnPropertyChanged(new(nameof(Source)));
            OnPropertyChanged(new(nameof(Document)));
            RefreshWhenReady();
        }
    }

    /// <summary>Gets or sets a value that indicates whether the query runs asynchronously.</summary>
    [DefaultValue(true)]
    public bool IsAsynchronous
    {
        get => _isAsynchronous;
        set
        {
            if (_isAsynchronous == value)
            {
                return;
            }

            _isAsynchronous = value;
            OnPropertyChanged(new(nameof(IsAsynchronous)));
        }
    }

    /// <summary>Gets or sets the location the document is loaded from.</summary>
    public Uri Source
    {
        get => _source;
        set
        {
            if (_source == value)
            {
                return;
            }

            DetachLiveResult();
            _source = value;
            OnPropertyChanged(new(nameof(Source)));
            RefreshWhenReady();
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
            RefreshWhenReady();
        }
    }

    /// <summary>Gets the serializer for the document that the provider holds.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public IXmlSerializable XmlSerializer => _xmlSerializer ??= new DocumentSerializer(this);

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
            RefreshWhenReady();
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

    /// <summary>Determines whether the source should be serialized.</summary>
    /// <returns>Whether a source is set.</returns>
    public bool ShouldSerializeSource() => _source is not null;

    /// <summary>Determines whether the XML serializer should be serialized.</summary>
    /// <returns>Whether a document is held.</returns>
    public bool ShouldSerializeXmlSerializer() => _document is not null;

    /// <summary>Determines whether the XPath query should be serialized.</summary>
    /// <returns>Whether an XPath query is set.</returns>
    public bool ShouldSerializeXPath() => !string.IsNullOrEmpty(_xpathExpression);

    /// <summary>Resolves a relative source against the parser base URI once the object is initialized.</summary>
    protected override void EndInit()
    {
        if (_source is { IsAbsoluteUri: false } relative && _baseUri is not null)
        {
            Source = new(_baseUri, relative);
        }

        base.EndInit();
    }

    /// <summary>Starts the query with the current settings.</summary>
    protected override void BeginQuery()
    {
        DetachLiveResult();
        var query = new XmlQuery(_document, _source, _xpathExpression, _namespaceManager, _queryVersion);
        if (_isAsynchronous)
        {
            _ = ThreadPool.QueueUserWorkItem(PublishQuery, (this, query), false);
            return;
        }

        PublishQuery((this, query));
    }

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

    /// <summary>Keeps a document that a query loaded from the source, so that <see cref="Document"/> reflects it.</summary>
    /// <param name="state">The provider and the loaded document, or null when no document was loaded.</param>
    /// <returns>Always null.</returns>
    private static object AdoptLoadedDocument(object state)
    {
        var (provider, result, query) = ((XmlDataProvider, QueryResult, XmlQuery))state;
        if (result.Loaded is not null)
        {
            provider._document = result.Loaded;
        }

        if (result.Data is not XmlDataProviderLiveResult liveResult)
        {
            return null;
        }

        provider._liveResult = liveResult;
        liveResult.Start(provider._document, query.XPath, query.NamespaceManager);
        return null;
    }

    /// <summary>Loads the document when a source is set, then selects the data.</summary>
    /// <param name="query">The settings captured when the query started.</param>
    /// <returns>The query result.</returns>
    private static QueryResult Execute(XmlQuery query)
    {
        try
        {
            XmlDocument loaded = null;
            var document = query.Document;
            if (query.Source is not null)
            {
                if (!query.Source.IsAbsoluteUri)
                {
                    throw new InvalidOperationException("The source must be an absolute URI or be resolved against a base URI.");
                }

                loaded = new();
                loaded.Load(query.Source.IsFile ? query.Source.LocalPath : query.Source.AbsoluteUri);
                document = loaded;
            }

            if (document is null)
            {
                return new(null, null, null);
            }

            var data = new XmlDataProviderLiveResult(document.SelectNodes(string.IsNullOrEmpty(query.XPath) ? "/" : query.XPath, query.NamespaceManager));
            return new(data, null, loaded);
        }
        catch (Exception exception)
        {
            return new(null, exception, null);
        }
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

        OnQueryFinished(result.Data, result.Error, AdoptLoadedDocument, (this, result, query));
    }

    /// <summary>Refreshes changed query settings when initialization is not deferred.</summary>
    private void RefreshWhenReady()
    {
        if (IsRefreshDeferred)
        {
            return;
        }

        Refresh();
    }

    /// <summary>Retires event subscriptions before the provider changes its active input.</summary>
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

    /// <summary>Reads and writes the document as the root element that the provider holds.</summary>
    /// <param name="owner">The provider that holds the document.</param>
    private sealed class DocumentSerializer(XmlDataProvider owner) : IXmlSerializable
    {
        /// <summary>Returns no schema, because the document carries its own.</summary>
        /// <returns>Null.</returns>
        public XmlSchema GetSchema() => null;

        /// <summary>Reads the current element as the document root.</summary>
        /// <param name="reader">The reader positioned at the element.</param>
        public void ReadXml(XmlReader reader)
        {
            var document = new XmlDocument();
            _ = document.AppendChild(document.ReadNode(reader));
            owner._document = document;
        }

        /// <summary>Writes the document root element.</summary>
        /// <param name="writer">The writer.</param>
        public void WriteXml(XmlWriter writer) => owner._document?.DocumentElement?.WriteTo(writer);
    }

    /// <summary>Captures the settings of one query.</summary>
    /// <param name="Document">The document to query when no source is set.</param>
    /// <param name="Source">The location to load the document from.</param>
    /// <param name="XPath">The XPath query.</param>
    /// <param name="NamespaceManager">The namespaces that the query uses.</param>
    /// <param name="Version">The generation identifying the active query.</param>
    private sealed record XmlQuery(XmlDocument Document, Uri Source, string XPath, XmlNamespaceManager NamespaceManager, int Version);
}

#nullable restore
