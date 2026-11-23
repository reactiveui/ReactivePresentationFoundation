// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Annotations/Storage/XmlStreamStore.cs.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.XPath;
using MS.Internal.Annotations.Storage;

namespace System.Windows.Annotations.Storage;

/// <summary>Stores annotations as XML in a stream.</summary>
/// <remarks>The store keeps the XML document it loaded and writes the annotations that changed back into it, so content that the store does not interpret stays where it was.</remarks>
[SuppressMessage("Design", "SST1901", Justification = "The inherited protected SyncRoot is the WPF synchronization object; the type is sealed so no outside code can derive.")]
public sealed partial class XmlStreamStore : AnnotationStore
{
    /// <summary>The namespace of the XAML presentation schema, which the store always recognizes.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The namespaces the store recognizes without registration.</summary>
    private static readonly Uri[] PredefinedNamespaces =
    [
        new(AnnotationXml.CoreNamespace),
        new(AnnotationXml.BaseNamespace),
        new(PresentationNamespace),
    ];

    /// <summary>The namespaces found in the stream that the store does not know.</summary>
    private readonly List<Uri> _ignoredNamespaces = [];

    /// <summary>The annotation instances that the store handed out.</summary>
    private StoreAnnotationsMap? _storeAnnotationsMap;

    /// <summary>The document that holds the XML of the stream.</summary>
    private XmlDocument? _document;

    /// <summary>The prefixes of the annotation namespaces for the XPath queries.</summary>
    private XmlNamespaceManager? _namespaceManager;

    /// <summary>The root element of the annotations.</summary>
    private XPathNavigator? _rootNavigator;

    /// <summary>The stream that backs the store.</summary>
    private Stream? _stream;

    /// <summary>Whether the in-memory content differs from the stream.</summary>
    private bool _dirty;

    /// <summary>Initializes a new instance of the <see cref="XmlStreamStore"/> class over a seekable stream.</summary>
    /// <param name="stream">The stream that holds the annotations as XML.</param>
    public XmlStreamStore(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanSeek)
        {
            throw new ArgumentException("The stream does not support seeking.", nameof(stream));
        }

        SetStream(stream, null);
    }

    /// <summary>Initializes a new instance of the <see cref="XmlStreamStore"/> class with additional known namespaces.</summary>
    /// <param name="stream">The stream that holds the annotations as XML.</param>
    /// <param name="knownNamespaces">The known namespaces, each with the namespaces that are compatible with it.</param>
    public XmlStreamStore(Stream stream, IDictionary<Uri, IList<Uri>> knownNamespaces)
    {
        ArgumentNullException.ThrowIfNull(stream);
        SetStream(stream, knownNamespaces);
    }

    /// <summary>Gets the namespaces the store recognizes without registration.</summary>
    public static IList<Uri> WellKnownNamespaces => [.. PredefinedNamespaces];

    /// <summary>Gets or sets a value indicating whether the store flushes after each operation.</summary>
    public override bool AutoFlush
    {
        get
        {
            lock (SyncRoot)
            {
                return field;
            }
        }

        set
        {
            lock (SyncRoot)
            {
                field = value;
                if (value)
                {
                    Flush();
                }
            }
        }
    }

    /// <summary>Gets the namespaces found in the stream that the store ignored.</summary>
    public IList<Uri> IgnoredNamespaces => _ignoredNamespaces;

    /// <summary>Gets the namespaces that are compatible with a well-known namespace.</summary>
    /// <param name="name">The namespace.</param>
    /// <returns>Null, because the built-in namespaces have no compatible namespaces.</returns>
    [SuppressMessage("Design", "SST2306", Justification = "WPF 10.0.13 returns null here, so the public contract keeps it.")]
    public static IList<Uri>? GetWellKnownCompatibleNamespaces(Uri name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return null;
    }

    /// <summary>Adds an annotation to the store.</summary>
    /// <param name="newAnnotation">The annotation to add.</param>
    public override void AddAnnotation(Annotation newAnnotation)
    {
        ArgumentNullException.ThrowIfNull(newAnnotation);
        lock (SyncRoot)
        {
            CheckStatus();
            if (GetAnnotationNodeForId(newAnnotation.Id) is not null || _storeAnnotationsMap!.FindAnnotation(newAnnotation.Id) is not null)
            {
                throw new ArgumentException("The annotation already exists in the store.", nameof(newAnnotation));
            }

            _storeAnnotationsMap!.AddAnnotation(newAnnotation, true);
        }

        OnStoreContentChanged(new(StoreContentAction.Added, newAnnotation));
    }

    /// <summary>Deletes an annotation from the store.</summary>
    /// <param name="annotationId">The identifier of the annotation to delete.</param>
    /// <returns>The deleted annotation, or null when none has the identifier.</returns>
    public override Annotation? DeleteAnnotation(Guid annotationId)
    {
        Annotation? annotation;
        lock (SyncRoot)
        {
            CheckStatus();
            annotation = _storeAnnotationsMap!.FindAnnotation(annotationId);
            var editor = GetAnnotationNodeForId(annotationId);
            if (editor is not null)
            {
                annotation ??= ReadAnnotation(editor);
                editor.DeleteSelf();
            }

            _storeAnnotationsMap.RemoveAnnotation(annotationId);
        }

        if (annotation is not null)
        {
            OnStoreContentChanged(new(StoreContentAction.Deleted, annotation));
        }

        return annotation;
    }

    /// <summary>Writes the annotations that changed into the document and the document to the stream, truncating the stream to the data written.</summary>
    public override void Flush()
    {
        lock (SyncRoot)
        {
            CheckStatus();
            if (!_stream!.CanWrite)
            {
                throw new UnauthorizedAccessException("The stream cannot be written to.");
            }

            if (!_dirty)
            {
                return;
            }

            SerializeAnnotations();
            _stream.Position = 0;
            _stream.SetLength(0);
            _document!.PreserveWhitespace = true;
            _document.Save(_stream);
            _stream.Flush();
            _dirty = false;
        }
    }

    /// <summary>Gets the annotation with an identifier.</summary>
    /// <param name="annotationId">The identifier to find.</param>
    /// <returns>The annotation, or null when none has the identifier.</returns>
    public override Annotation? GetAnnotation(Guid annotationId)
    {
        lock (SyncRoot)
        {
            CheckStatus();
            var annotation = _storeAnnotationsMap!.FindAnnotation(annotationId);
            if (annotation is not null)
            {
                return annotation;
            }

            var editor = GetAnnotationNodeForId(annotationId);
            if (editor is null)
            {
                return null;
            }

            annotation = ReadAnnotation(editor);
            _storeAnnotationsMap.AddAnnotation(annotation, false);
            return annotation;
        }
    }

    /// <summary>Gets the annotations that have an anchor locator starting with the parts of a locator, as the XPath query of WPF finds them in the stored XML.</summary>
    /// <param name="anchorLocator">The locator the anchors must start with.</param>
    /// <returns>The matching annotations; never null.</returns>
    public override IList<Annotation> GetAnnotations(ContentLocator anchorLocator)
    {
        ArgumentNullException.ThrowIfNull(anchorLocator);
        StringBuilder query = new();
        _ = query.Append(CultureInfo.InvariantCulture, $"//{AnnotationXml.CorePrefix}:{AnnotationXml.LocatorElement}");
        if (anchorLocator.Parts.Count > 0)
        {
            _ = query.Append("/child::*[1]/self::");
            AppendPartsQuery(query, anchorLocator);
        }

        _ = query.Append(CultureInfo.InvariantCulture, $"/ancestor::{AnnotationXml.CorePrefix}:{AnnotationXml.AnchorsElement}");
        _ = query.Append(CultureInfo.InvariantCulture, $"/ancestor::{AnnotationXml.CorePrefix}:{AnnotationXml.AnnotationElement}");
        return InternalGetAnnotations(query.ToString(), anchorLocator);
    }

    /// <summary>Gets all annotations in the store.</summary>
    /// <returns>The annotations; never null.</returns>
    public override IList<Annotation> GetAnnotations() =>
        InternalGetAnnotations($"//{AnnotationXml.CorePrefix}:{AnnotationXml.AnnotationElement}", null);

    /// <summary>Releases the resources of the store without closing the stream.</summary>
    /// <param name="disposing">True to release managed resources too.</param>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        lock (SyncRoot)
        {
            Cleanup();
        }
    }

    /// <summary>Marks the store as changed, then raises the event.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnStoreContentChanged(StoreContentChangedEventArgs e)
    {
        lock (SyncRoot)
        {
            _dirty = true;
        }

        base.OnStoreContentChanged(e);
    }

    /// <summary>Reads an annotation from its element.</summary>
    /// <param name="editor">The navigator on the annotation element.</param>
    /// <returns>The annotation.</returns>
    private static Annotation ReadAnnotation(XPathNavigator editor)
    {
        using var reader = editor.ReadSubtree();
        return AnnotationXml.ReadElement<Annotation>(reader);
    }

    /// <summary>Appends the XPath steps for the parts of a locator, each part a following sibling of the one before.</summary>
    /// <param name="query">The query that is built.</param>
    /// <param name="locator">The locator.</param>
    private void AppendPartsQuery(StringBuilder query, ContentLocator locator)
    {
        for (var i = 0; i < locator.Parts.Count; i++)
        {
            if (locator.Parts[i] is null)
            {
                continue;
            }

            if (i > 0)
            {
                _ = query.Append("/following-sibling::");
            }

            _ = query.Append(locator.Parts[i].GetQueryFragment(_namespaceManager!));
        }
    }

    /// <summary>Gets the identifiers of the annotations that an XPath query selects.</summary>
    /// <param name="queryExpression">The query.</param>
    /// <returns>The identifiers.</returns>
    private List<Guid> FindAnnotationIds(string queryExpression)
    {
        var iterator = _document!.CreateNavigator()!.Select(queryExpression, _namespaceManager);
        List<Guid> ids = [with(iterator.Count)];
        foreach (XPathNavigator node in iterator)
        {
            var nodeId = node.GetAttribute(AnnotationXml.IdAttribute, string.Empty);
            if (string.IsNullOrEmpty(nodeId))
            {
                throw new XmlException($"The required attribute '{AnnotationXml.IdAttribute}' is missing on element '{AnnotationXml.AnnotationElement}'.");
            }

            try
            {
                ids.Add(XmlConvert.ToGuid(nodeId));
            }
            catch (FormatException fe)
            {
                throw new InvalidOperationException("The identifier of an annotation cannot be parsed.", fe);
            }
        }

        return ids;
    }

    /// <summary>Runs a query on the stored XML and on the annotations that were handed out, and merges the results.</summary>
    /// <param name="query">The XPath query for the stored XML.</param>
    /// <param name="anchorLocator">The locator for the annotations that were handed out, or null for all of them.</param>
    /// <returns>The annotations: those of the map first, then those that only the stored XML has.</returns>
    private List<Annotation> InternalGetAnnotations(string query, ContentLocator? anchorLocator)
    {
        lock (SyncRoot)
        {
            CheckStatus();
            var annotationIds = FindAnnotationIds(query);
            var mapAnnotations = anchorLocator is null ? _storeAnnotationsMap!.FindAnnotations() : _storeAnnotationsMap!.FindAnnotations(anchorLocator);
            List<Annotation> annotations = [.. mapAnnotations.Values];
            foreach (var annotationId in annotationIds)
            {
                if (!mapAnnotations.ContainsKey(annotationId))
                {
                    annotations.Add(GetAnnotation(annotationId)!);
                }
            }

            return annotations;
        }
    }

    /// <summary>Selects the element of the annotation with an identifier.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>A navigator on the element, or null.</returns>
    private XPathNavigator? GetAnnotationNodeForId(Guid id)
    {
        var query = $"//{AnnotationXml.CorePrefix}:{AnnotationXml.AnnotationElement}[@{AnnotationXml.IdAttribute}=\"{XmlConvert.ToString(id)}\"]";
        var iterator = _document!.CreateNavigator()!.Select(query, _namespaceManager);
        return iterator.MoveNext() ? iterator.Current!.Clone() : null;
    }

    /// <summary>Throws when the store is disposed or has no stream.</summary>
    private void CheckStatus()
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        if (_stream is not null)
        {
            return;
        }

        throw new InvalidOperationException("No stream has been set on the store.");
    }

    /// <summary>Writes each annotation that changed into the document, in place of its element or at the end of the root.</summary>
    private void SerializeAnnotations()
    {
        foreach (var annotation in _storeAnnotationsMap!.FindDirtyAnnotations())
        {
            var editor = GetAnnotationNodeForId(annotation.Id);
            if (editor is null)
            {
                using var appendWriter = _rootNavigator!.CreateNavigator().AppendChild();
                AnnotationXml.WriteElement(appendWriter, AnnotationXml.AnnotationElement, annotation);
                continue;
            }

            using (var writer = editor.InsertBefore())
            {
                AnnotationXml.WriteElement(writer, AnnotationXml.AnnotationElement, annotation);
            }

            editor.DeleteSelf();
        }

        _storeAnnotationsMap.ValidateDirtyAnnotations();
    }

    /// <summary>Marks the store as changed and forwards an author change.</summary>
    /// <param name="sender">The annotation.</param>
    /// <param name="e">The event data.</param>
    private void HandleAuthorChanged(object sender, AnnotationAuthorChangedEventArgs e)
    {
        MarkDirty();
        OnAuthorChanged(e);
    }

    /// <summary>Marks the store as changed and forwards an anchor change.</summary>
    /// <param name="sender">The annotation.</param>
    /// <param name="e">The event data.</param>
    private void HandleAnchorChanged(object sender, AnnotationResourceChangedEventArgs e)
    {
        MarkDirty();
        OnAnchorChanged(e);
    }

    /// <summary>Marks the store as changed and forwards a cargo change.</summary>
    /// <param name="sender">The annotation.</param>
    /// <param name="e">The event data.</param>
    private void HandleCargoChanged(object sender, AnnotationResourceChangedEventArgs e)
    {
        MarkDirty();
        OnCargoChanged(e);
    }

    /// <summary>Marks the in-memory content as different from the stream.</summary>
    private void MarkDirty()
    {
        lock (SyncRoot)
        {
            _dirty = true;
        }
    }

    /// <summary>Discards the document and the annotations that were handed out.</summary>
    private void Cleanup()
    {
        _storeAnnotationsMap?.Clear();
        _storeAnnotationsMap = null;
        _stream = null;
        _document = null;
        _rootNavigator = null;
        _namespaceManager = null;
    }

    /// <summary>Sets the stream of the store and loads it.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="knownNamespaces">The additional known namespaces, which may be null.</param>
    private void SetStream(Stream stream, IDictionary<Uri, IList<Uri>>? knownNamespaces)
    {
        try
        {
            lock (SyncRoot)
            {
                _storeAnnotationsMap = new(HandleAuthorChanged, HandleAnchorChanged, HandleCargoChanged);
                _stream = stream;
                LoadStream(knownNamespaces);
            }
        }
        catch
        {
            lock (SyncRoot)
            {
                Cleanup();
            }

            throw;
        }
    }
}
