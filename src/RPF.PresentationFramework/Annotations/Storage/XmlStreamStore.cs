// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Windows.Markup;
using System.Xml;

namespace System.Windows.Annotations.Storage;

/// <summary>Stores annotations as XML in a stream.</summary>
[SuppressMessage("Design", "SST1901", Justification = "The inherited protected SyncRoot is the WPF synchronization object; the type is sealed so no outside code can derive.")]
public sealed class XmlStreamStore : AnnotationStore
{
    /// <summary>The namespace of the XAML presentation schema, which the store always recognizes.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The name of the root element of the stored XML.</summary>
    private const string RootElement = "Annotations";

    /// <summary>The namespaces the store recognizes without registration.</summary>
    private static readonly Uri[] PredefinedNamespaces =
    [
        new(AnnotationXml.CoreNamespace),
        new(AnnotationXml.BaseNamespace),
        new(PresentationNamespace),
    ];

    /// <summary>The annotations of the store, in the order they were added or read.</summary>
    private readonly List<Annotation> _annotations = [];

    /// <summary>The namespaces found in the stream that the store does not know.</summary>
    private readonly List<Uri> _ignoredNamespaces = [];

    /// <summary>The namespaces the store recognizes, including the registered ones.</summary>
    private readonly HashSet<string> _knownNamespaces = [];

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
            if (Find(newAnnotation.Id) is not null)
            {
                throw new ArgumentException("The annotation already exists in the store.", nameof(newAnnotation));
            }

            Attach(newAnnotation);
            _annotations.Add(newAnnotation);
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
            annotation = Find(annotationId);
            if (annotation is not null)
            {
                Detach(annotation);
                _ = _annotations.Remove(annotation);
            }
        }

        if (annotation is not null)
        {
            OnStoreContentChanged(new(StoreContentAction.Deleted, annotation));
        }

        return annotation;
    }

    /// <summary>Writes the annotations to the stream when they changed, truncating the stream to the data written.</summary>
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

            _stream.Position = 0;
            _stream.SetLength(0);
            using (var writer = XmlWriter.Create(_stream, new() { Encoding = new UTF8Encoding(false), CloseOutput = false }))
            {
                WriteAnnotations(writer);
            }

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
            return Find(annotationId);
        }
    }

    /// <summary>Gets the annotations that have an anchor locator starting with the parts of a locator.</summary>
    /// <param name="anchorLocator">The locator the anchors must start with.</param>
    /// <returns>The matching annotations; never null.</returns>
    public override IList<Annotation> GetAnnotations(ContentLocator anchorLocator)
    {
        ArgumentNullException.ThrowIfNull(anchorLocator);
        lock (SyncRoot)
        {
            CheckStatus();
            List<Annotation> matches = [];
            foreach (var annotation in _annotations)
            {
                if (HasMatchingAnchor(annotation, anchorLocator))
                {
                    matches.Add(annotation);
                }
            }

            return matches;
        }
    }

    /// <summary>Gets all annotations in the store.</summary>
    /// <returns>The annotations; never null.</returns>
    public override IList<Annotation> GetAnnotations()
    {
        lock (SyncRoot)
        {
            CheckStatus();
            return [.. _annotations];
        }
    }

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
            foreach (var annotation in _annotations)
            {
                Detach(annotation);
            }

            _annotations.Clear();
            _stream = null;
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

    /// <summary>Checks that the known namespaces contain no null or duplicated namespace.</summary>
    /// <param name="knownNamespaces">The namespaces to check, which may be null.</param>
    /// <returns>All the namespaces, known and compatible.</returns>
    private static HashSet<string> CheckKnownNamespaces(IDictionary<Uri, IList<Uri>>? knownNamespaces)
    {
        HashSet<string> all = [];
        foreach (var predefined in PredefinedNamespaces)
        {
            _ = all.Add(predefined.ToString());
        }

        if (knownNamespaces is null)
        {
            return all;
        }

        foreach (var known in knownNamespaces.Keys)
        {
            AddUnique(all, known, nameof(knownNamespaces));
        }

        foreach (var compatible in knownNamespaces.Values)
        {
            if (compatible is null)
            {
                continue;
            }

            foreach (var name in compatible)
            {
                AddUnique(all, name, nameof(knownNamespaces));
            }
        }

        return all;
    }

    /// <summary>Adds a namespace to a set, rejecting null and duplicated values.</summary>
    /// <param name="all">The set.</param>
    /// <param name="name">The namespace.</param>
    /// <param name="parameterName">The parameter name for the exception.</param>
    private static void AddUnique(HashSet<string> all, Uri? name, string parameterName)
    {
        if (name is null)
        {
            throw new ArgumentException("A namespace is null.", parameterName);
        }

        if (all.Add(name.ToString()))
        {
            return;
        }

        throw new ArgumentException("A namespace is duplicated.", parameterName);
    }

    /// <summary>Determines whether an annotation has an anchor locator that starts with a locator.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <param name="locator">The locator to look for.</param>
    /// <returns>True when a locator of an anchor starts with the parts of <paramref name="locator"/>.</returns>
    private static bool HasMatchingAnchor(Annotation annotation, ContentLocator locator)
    {
        foreach (var anchor in annotation.Anchors)
        {
            foreach (var candidate in anchor.ContentLocators)
            {
                if (candidate is ContentLocator single && single.StartsWith(locator))
                {
                    return true;
                }

                if (candidate is ContentLocatorGroup group && StartsWithAny(group, locator))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Declares the namespaces that a known namespace is compatible with.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="knownNamespaces">The known namespaces and the old namespaces that they replace.</param>
    private static void DeclareCompatibility(XmlCompatibilityReader reader, IDictionary<Uri, IList<Uri>>? knownNamespaces)
    {
        if (knownNamespaces is null)
        {
            return;
        }

        foreach (var item in knownNamespaces)
        {
            if (item.Value is null)
            {
                continue;
            }

            foreach (var name in item.Value)
            {
                reader.DeclareNamespaceCompatibility(item.Key.ToString(), name.ToString());
            }
        }
    }

    /// <summary>Determines whether any locator of a group starts with a locator.</summary>
    /// <param name="group">The group.</param>
    /// <param name="locator">The locator to look for.</param>
    /// <returns>True when a locator of the group matches.</returns>
    private static bool StartsWithAny(ContentLocatorGroup group, ContentLocator locator)
    {
        foreach (var member in group.Locators)
        {
            if (member.StartsWith(locator))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Starts listening to the change events of an annotation.</summary>
    /// <param name="annotation">The annotation.</param>
    private void Attach(Annotation annotation)
    {
        annotation.AuthorChanged += HandleAuthorChanged;
        annotation.AnchorChanged += HandleAnchorChanged;
        annotation.CargoChanged += HandleCargoChanged;
    }

    /// <summary>Stops listening to the change events of an annotation.</summary>
    /// <param name="annotation">The annotation.</param>
    private void Detach(Annotation annotation)
    {
        annotation.AuthorChanged -= HandleAuthorChanged;
        annotation.AnchorChanged -= HandleAnchorChanged;
        annotation.CargoChanged -= HandleCargoChanged;
    }

    /// <summary>Finds an annotation by identifier.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>The annotation, or null.</returns>
    private Annotation? Find(Guid id)
    {
        foreach (var annotation in _annotations)
        {
            if (annotation.Id == id)
            {
                return annotation;
            }
        }

        return null;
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

    /// <summary>Writes the root element and every annotation.</summary>
    /// <param name="writer">The writer.</param>
    private void WriteAnnotations(XmlWriter writer)
    {
        writer.WriteStartDocument();
        writer.WriteStartElement(AnnotationXml.CorePrefix, RootElement, AnnotationXml.CoreNamespace);
        writer.WriteAttributeString(AnnotationXml.XmlnsPrefix, AnnotationXml.BasePrefix, null, AnnotationXml.BaseNamespace);
        foreach (var annotation in _annotations)
        {
            AnnotationXml.WriteElement(writer, AnnotationXml.AnnotationElement, annotation);
        }

        writer.WriteEndElement();
        writer.WriteEndDocument();
    }

    /// <summary>Loads the annotations from the stream, ignoring elements in unknown namespaces.</summary>
    /// <param name="knownNamespaces">The known namespaces and the old namespaces that they replace, or null.</param>
    private void Load(IDictionary<Uri, IList<Uri>>? knownNamespaces)
    {
        if (_stream!.Length == 0)
        {
            return;
        }

        _stream.Position = 0;
        var document = new XmlDocument();
        using var baseReader = XmlReader.Create(_stream, new() { DtdProcessing = DtdProcessing.Prohibit, CloseInput = false });
        using var reader = new XmlCompatibilityReader(baseReader, IsXmlNamespaceSupported, _knownNamespaces);
        DeclareCompatibility(reader, knownNamespaces);
        document.Load(reader);
        foreach (XmlNode node in document.DocumentElement?.ChildNodes ?? throw new XmlException("The stream has no root element."))
        {
            if (node is not XmlElement element)
            {
                continue;
            }

            if (element.NamespaceURI == AnnotationXml.CoreNamespace && element.LocalName == AnnotationXml.AnnotationElement)
            {
                using var nodeReader = new XmlNodeReader(element);
                var annotation = AnnotationXml.ReadElement<Annotation>(nodeReader);
                Attach(annotation);
                _annotations.Add(annotation);
            }
        }
    }

    /// <summary>Records a namespace that the store does not know as ignored, and reports that it is not supported.</summary>
    /// <param name="xmlNamespace">The namespace.</param>
    /// <param name="newXmlNamespace">The replacement namespace, which is never given.</param>
    /// <returns>False.</returns>
    private bool IsXmlNamespaceSupported(string xmlNamespace, out string newXmlNamespace)
    {
        newXmlNamespace = null!;
        if (string.IsNullOrEmpty(xmlNamespace))
        {
            return false;
        }

        if (!Uri.IsWellFormedUriString(xmlNamespace, UriKind.RelativeOrAbsolute))
        {
            throw new ArgumentException($"The namespace '{xmlNamespace}' is not a valid URI.", nameof(xmlNamespace));
        }

        Uri namespaceUri = new(xmlNamespace, UriKind.RelativeOrAbsolute);
        if (_ignoredNamespaces.Contains(namespaceUri))
        {
            return false;
        }

        _ignoredNamespaces.Add(namespaceUri);
        return false;
    }

    /// <summary>Sets the stream of the store and loads it.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="knownNamespaces">The additional known namespaces, which may be null.</param>
    private void SetStream(Stream stream, IDictionary<Uri, IList<Uri>>? knownNamespaces)
    {
        _knownNamespaces.UnionWith(CheckKnownNamespaces(knownNamespaces));
        _stream = stream;
        try
        {
            Load(knownNamespaces);
        }
        catch
        {
            _stream = null;
            _annotations.Clear();
            throw;
        }
    }
}
