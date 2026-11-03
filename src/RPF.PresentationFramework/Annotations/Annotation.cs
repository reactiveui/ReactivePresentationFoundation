// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

namespace System.Windows.Annotations;

/// <summary>Holds the anchors, authors and cargo of one annotation.</summary>
public sealed class Annotation : IXmlSerializable
{
    /// <summary>The anchors of the annotation, created on first use so that it does not capture the annotation during construction.</summary>
    private ObservedCollection<AnnotationResource>? _anchors;

    /// <summary>The authors of the annotation, created on first use.</summary>
    private ObservedCollection<string>? _authors;

    /// <summary>The cargo of the annotation, created on first use.</summary>
    private ObservedCollection<AnnotationResource>? _cargos;

    /// <summary>Initializes a new instance of the <see cref="Annotation"/> class with no annotation type.</summary>
    public Annotation()
        : this(XmlQualifiedName.Empty)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Annotation"/> class with a new identifier and the current time.</summary>
    /// <param name="annotationType">The annotation type.</param>
    public Annotation(XmlQualifiedName annotationType)
        : this(annotationType, Guid.NewGuid(), TimeProvider.System.GetUtcNow().UtcDateTime, TimeProvider.System.GetUtcNow().UtcDateTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Annotation"/> class with the given identity and times.</summary>
    /// <param name="annotationType">The annotation type.</param>
    /// <param name="id">The identifier.</param>
    /// <param name="creationTime">The creation time.</param>
    /// <param name="lastModificationTime">The last modification time.</param>
    [SuppressMessage("Usage", "SST2016", Justification = "WPF 10.0.13 uses DateTime here, so the public contract keeps it.")]
    public Annotation(XmlQualifiedName annotationType, Guid id, DateTime creationTime, DateTime lastModificationTime)
    {
        ArgumentNullException.ThrowIfNull(annotationType);
        AnnotationType = annotationType;
        Id = id;
        CreationTime = creationTime;
        LastModificationTime = lastModificationTime;
    }

    /// <summary>Raised when an anchor is added, removed or replaced.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    public event AnnotationResourceChangedEventHandler? AnchorChanged;

    /// <summary>Raised when an author is added, removed or replaced.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    public event AnnotationAuthorChangedEventHandler? AuthorChanged;

    /// <summary>Raised when cargo is added, removed or replaced.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    public event AnnotationResourceChangedEventHandler? CargoChanged;

    /// <summary>Gets the anchors of the annotation.</summary>
    public Collection<AnnotationResource> Anchors => _anchors ??= new(OnAnchorChanged);

    /// <summary>Gets the annotation type.</summary>
    public XmlQualifiedName AnnotationType { get; }

    /// <summary>Gets the authors of the annotation.</summary>
    public Collection<string> Authors => _authors ??= new(OnAuthorChanged);

    /// <summary>Gets the cargo of the annotation.</summary>
    public Collection<AnnotationResource> Cargos => _cargos ??= new(OnCargoChanged);

    /// <summary>Gets the time the annotation was created.</summary>
    [SuppressMessage("Usage", "SST2016", Justification = "WPF 10.0.13 uses DateTime here, so the public contract keeps it.")]
    public DateTime CreationTime { get; }

    /// <summary>Gets the identifier of the annotation.</summary>
    public Guid Id { get; }

    /// <summary>Gets the time the annotation was last modified.</summary>
    [SuppressMessage("Usage", "SST2016", Justification = "WPF 10.0.13 uses DateTime here, so the public contract keeps it.")]
    public DateTime LastModificationTime { get; }

    /// <summary>Gets the XML schema of the annotation, which is not defined.</summary>
    /// <returns>Null.</returns>
    public XmlSchema? GetSchema() => null;

    /// <summary>Reads the annotation from XML, which is not supported yet.</summary>
    /// <param name="reader">The reader.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public void ReadXml(XmlReader reader) =>
        throw new NotSupportedException("Reading annotations from XML is not supported yet.");

    /// <summary>Writes the annotation to XML, which is not supported yet.</summary>
    /// <param name="writer">The writer.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public void WriteXml(XmlWriter writer) =>
        throw new NotSupportedException("Writing annotations to XML is not supported yet.");

    /// <summary>Raises the anchor changed event.</summary>
    /// <param name="action">The change.</param>
    /// <param name="resource">The anchor.</param>
    private void OnAnchorChanged(AnnotationAction action, AnnotationResource resource) =>
        AnchorChanged?.Invoke(this, new(this, action, resource));

    /// <summary>Raises the author changed event.</summary>
    /// <param name="action">The change.</param>
    /// <param name="author">The author.</param>
    private void OnAuthorChanged(AnnotationAction action, string author) =>
        AuthorChanged?.Invoke(this, new(this, action, author));

    /// <summary>Raises the cargo changed event.</summary>
    /// <param name="action">The change.</param>
    /// <param name="resource">The cargo.</param>
    private void OnCargoChanged(AnnotationAction action, AnnotationResource resource) =>
        CargoChanged?.Invoke(this, new(this, action, resource));
}
