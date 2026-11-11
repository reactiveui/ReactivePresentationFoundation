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
    public XmlQualifiedName AnnotationType { get; private set; }

    /// <summary>Gets the authors of the annotation.</summary>
    public Collection<string> Authors => _authors ??= new(OnAuthorChanged);

    /// <summary>Gets the cargo of the annotation.</summary>
    public Collection<AnnotationResource> Cargos => _cargos ??= new(OnCargoChanged);

    /// <summary>Gets the time the annotation was created.</summary>
    [SuppressMessage("Usage", "SST2016", Justification = "WPF 10.0.13 uses DateTime here, so the public contract keeps it.")]
    public DateTime CreationTime { get; private set; }

    /// <summary>Gets the identifier of the annotation.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the time the annotation was last modified.</summary>
    [SuppressMessage("Usage", "SST2016", Justification = "WPF 10.0.13 uses DateTime here, so the public contract keeps it.")]
    public DateTime LastModificationTime { get; private set; }

    /// <summary>Gets the XML schema of the annotation, which is not defined.</summary>
    /// <returns>Null.</returns>
    public XmlSchema? GetSchema() => null;

    /// <summary>Reads the annotation from XML.</summary>
    /// <param name="reader">The reader, positioned on the annotation element.</param>
    public void ReadXml(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ReadAttributes(reader);
        if (!reader.IsEmptyElement)
        {
            _ = reader.Read();
            while (!(reader.LocalName == AnnotationXml.AnnotationElement && reader.NodeType == XmlNodeType.EndElement))
            {
                ReadCollectionElement(reader);
            }
        }

        _ = reader.Read();
    }

    /// <summary>Writes the annotation to XML.</summary>
    /// <param name="writer">The writer.</param>
    public void WriteXml(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        AnnotationXml.DeclareNamespaces(writer, true);
        writer.WriteAttributeString(AnnotationXml.IdAttribute, XmlConvert.ToString(Id));
        writer.WriteAttributeString(AnnotationXml.CreationTimeAttribute, XmlConvert.ToString(CreationTime, XmlDateTimeSerializationMode.RoundtripKind));
        writer.WriteAttributeString(AnnotationXml.LastModificationTimeAttribute, XmlConvert.ToString(LastModificationTime, XmlDateTimeSerializationMode.RoundtripKind));
        writer.WriteStartAttribute(AnnotationXml.TypeAttribute);
        writer.WriteQualifiedName(AnnotationType.Name, AnnotationType.Namespace);
        writer.WriteEndAttribute();
        if (_authors?.Count > 0)
        {
            writer.WriteStartElement(AnnotationXml.AuthorsElement, AnnotationXml.CoreNamespace);
            foreach (var author in _authors)
            {
                if (author is not null)
                {
                    writer.WriteElementString(AnnotationXml.BasePrefix, AnnotationXml.StringAuthorElement, AnnotationXml.BaseNamespace, author);
                }
            }

            writer.WriteEndElement();
        }

        WriteResources(writer, AnnotationXml.AnchorsElement, _anchors);
        WriteResources(writer, AnnotationXml.CargosElement, _cargos);
    }

    /// <summary>Writes a collection of resources as a core-namespace element.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="elementName">The collection element name.</param>
    /// <param name="resources">The resources, which may be null.</param>
    private static void WriteResources(XmlWriter writer, string elementName, Collection<AnnotationResource>? resources)
    {
        if (resources is null || resources.Count == 0)
        {
            return;
        }

        writer.WriteStartElement(elementName, AnnotationXml.CoreNamespace);
        foreach (var resource in resources)
        {
            if (resource is not null)
            {
                AnnotationXml.WriteElement(writer, AnnotationXml.ResourceElement, resource);
            }
        }

        writer.WriteEndElement();
    }

    /// <summary>Parses the value of the type attribute into a qualified name.</summary>
    /// <param name="reader">The reader whose namespace scope resolves the prefix.</param>
    /// <param name="value">The attribute value.</param>
    /// <returns>The qualified name.</returns>
    private static XmlQualifiedName ParseTypeName(XmlReader reader, string value)
    {
        var parts = value.Split(':', StringSplitOptions.TrimEntries);
        if (parts.Length == 1 && parts[0].Length > 0)
        {
            return new(parts[0]);
        }

        if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
        {
            throw new FormatException($"The value of attribute '{AnnotationXml.TypeAttribute}' is not valid.");
        }

        return new(parts[1], reader.LookupNamespace(parts[0]) ?? string.Empty);
    }

    /// <summary>Reads one anchors, cargos or authors element.</summary>
    /// <param name="reader">The reader, positioned on the element.</param>
    private void ReadCollectionElement(XmlReader reader)
    {
        if (reader.LocalName == AnnotationXml.AnchorsElement)
        {
            AnnotationXml.ReadCollection(reader, AnnotationXml.AnchorsElement, ReadAnchor);
            return;
        }

        if (reader.LocalName == AnnotationXml.CargosElement)
        {
            AnnotationXml.ReadCollection(reader, AnnotationXml.CargosElement, ReadCargo);
            return;
        }

        if (reader.LocalName != AnnotationXml.AuthorsElement)
        {
            throw new XmlException($"Invalid content in element '{AnnotationXml.AnnotationElement}'.");
        }

        AnnotationXml.ReadCollection(reader, AnnotationXml.AuthorsElement, ReadAuthor);
    }

    /// <summary>Reads one anchor resource element.</summary>
    /// <param name="reader">The reader, positioned on the element.</param>
    private void ReadAnchor(XmlReader reader) => Anchors.Add(AnnotationXml.ReadElement<AnnotationResource>(reader));

    /// <summary>Reads one cargo resource element.</summary>
    /// <param name="reader">The reader, positioned on the element.</param>
    private void ReadCargo(XmlReader reader) => Cargos.Add(AnnotationXml.ReadElement<AnnotationResource>(reader));

    /// <summary>Reads one string author element.</summary>
    /// <param name="reader">The reader, positioned on the element.</param>
    private void ReadAuthor(XmlReader reader)
    {
        if (reader.LocalName != AnnotationXml.StringAuthorElement || reader.NodeType != XmlNodeType.Element)
        {
            throw new XmlException($"Invalid content in element '{AnnotationXml.AnnotationElement}'.");
        }

        var isEmpty = reader.IsEmptyElement;
        var node = new XmlDocument().ReadNode(reader);
        if (isEmpty || node is null)
        {
            return;
        }

        Authors.Add(node.InnerText);
    }

    /// <summary>Reads the attributes of the annotation element.</summary>
    /// <param name="reader">The reader, positioned on the annotation element.</param>
    private void ReadAttributes(XmlReader reader)
    {
        var id = Guid.Empty;
        var created = DateTime.MinValue;
        var modified = DateTime.MinValue;
        XmlQualifiedName? type = null;
        while (reader.MoveToNextAttribute())
        {
            var value = reader.Value;
            if (string.IsNullOrEmpty(value))
            {
                continue;
            }

            var name = reader.LocalName;
            if (name == AnnotationXml.IdAttribute)
            {
                id = XmlConvert.ToGuid(value);
            }
            else if (name == AnnotationXml.CreationTimeAttribute)
            {
                created = XmlConvert.ToDateTime(value, XmlDateTimeSerializationMode.RoundtripKind);
            }
            else if (name == AnnotationXml.LastModificationTimeAttribute)
            {
                modified = XmlConvert.ToDateTime(value, XmlDateTimeSerializationMode.RoundtripKind);
            }
            else if (name == AnnotationXml.TypeAttribute)
            {
                type = ParseTypeName(reader, value);
            }
            else if (!AnnotationXml.IsNamespaceDeclaration(reader))
            {
                throw new XmlException($"Unexpected attribute '{name}' on element '{AnnotationXml.AnnotationElement}'.");
            }
        }

        _ = reader.MoveToContent();
        Initialize(id, created, modified, type);
    }

    /// <summary>Validates the attributes that were read and stores them.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="created">The creation time.</param>
    /// <param name="modified">The last modification time.</param>
    /// <param name="type">The annotation type.</param>
    private void Initialize(Guid id, DateTime created, DateTime modified, XmlQualifiedName? type)
    {
        if (id == Guid.Empty || created == DateTime.MinValue || modified == DateTime.MinValue || type is null)
        {
            throw new XmlException($"A required attribute is missing on element '{AnnotationXml.AnnotationElement}'.");
        }

        Id = id;
        CreationTime = created;
        LastModificationTime = modified;
        AnnotationType = type;
    }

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
