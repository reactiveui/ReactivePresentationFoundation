// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using MS.Internal.Annotations;

namespace System.Windows.Annotations;

/// <summary>Holds a named resource of an annotation, such as an anchor or cargo, with its content locators and XML content.</summary>
public sealed class AnnotationResource : IXmlSerializable, INotifyPropertyChanged, IOwnedObject
{
    /// <summary>The content locators of the resource.</summary>
    private readonly AnnotationObservableCollection<ContentLocatorBase> _locators = new();

    /// <summary>The XML content of the resource.</summary>
    private readonly XmlElementCollection _contents = [];

    /// <summary>Whether a collection owns the object.</summary>
    private readonly OwnedState _ownedState = new();

    /// <summary>The identifier of the resource.</summary>
    private Guid _id;

    /// <summary>The handlers of the property changed event.</summary>
    private PropertyChangedEventHandler? _propertyChanged;

    /// <summary>The name of the resource.</summary>
    private string? _name;

    /// <summary>Initializes a new instance of the <see cref="AnnotationResource"/> class with a new identifier.</summary>
    public AnnotationResource()
        : this(Guid.NewGuid())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationResource"/> class with an identifier.</summary>
    /// <param name="id">The identifier.</param>
    public AnnotationResource(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("The identifier must not be empty.", nameof(id));
        }

        _id = id;
        _locators.CollectionChanged += OnLocatorsChanged;
        _contents.CollectionChanged += OnContentsChanged;
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationResource"/> class with a new identifier and a name.</summary>
    /// <param name="name">The name.</param>
    public AnnotationResource(string name)
        : this(Guid.NewGuid())
    {
        ArgumentNullException.ThrowIfNull(name);
        _name = name;
    }

    /// <summary>Raised when a property of the resource changes.</summary>
    event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    /// <summary>Gets the content locators of the resource.</summary>
    public Collection<ContentLocatorBase> ContentLocators => _locators;

    /// <summary>Gets the XML content of the resource.</summary>
    public Collection<XmlElement> Contents => _contents;

    /// <summary>Gets the identifier of the resource.</summary>
    public Guid Id => _id;

    /// <summary>Gets or sets the name of the resource.</summary>
    public string? Name
    {
        get => _name;
        set
        {
            if (_name == value)
            {
                return;
            }

            _name = value;
            _propertyChanged?.Invoke(this, new(nameof(Name)));
        }
    }

    /// <summary>Gets or sets a value indicating whether a collection owns the resource.</summary>
    bool IOwnedObject.Owned
    {
        get => _ownedState.Owned;
        set => _ownedState.Owned = value;
    }

    /// <summary>Gets the XML schema of the resource, which is not defined.</summary>
    /// <returns>Null.</returns>
    public XmlSchema? GetSchema() => null;

    /// <summary>Reads the resource from XML.</summary>
    /// <param name="reader">The reader, positioned on the resource element.</param>
    public void ReadXml(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        var document = new XmlDocument();
        ReadAttributes(reader);
        if (!reader.IsEmptyElement)
        {
            _ = reader.Read();
            while (!(reader.LocalName == AnnotationXml.ResourceElement && reader.NodeType == XmlNodeType.EndElement))
            {
                if (reader.LocalName == AnnotationXml.LocatorGroupElement)
                {
                    ContentLocators.Add(AnnotationXml.ReadElement<ContentLocatorGroup>(reader));
                }
                else if (reader.LocalName == AnnotationXml.LocatorElement)
                {
                    ContentLocators.Add(AnnotationXml.ReadElement<ContentLocator>(reader));
                }
                else if (reader.NodeType == XmlNodeType.Element)
                {
                    Contents.Add((XmlElement)document.ReadNode(reader)!);
                }
                else
                {
                    throw new XmlException($"Invalid content in element '{AnnotationXml.ResourceElement}'.");
                }
            }
        }

        _ = reader.Read();
    }

    /// <summary>Writes the resource to XML.</summary>
    /// <param name="writer">The writer.</param>
    public void WriteXml(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        AnnotationXml.DeclareNamespaces(writer, false);
        writer.WriteAttributeString(AnnotationXml.IdAttribute, XmlConvert.ToString(_id));
        if (_name is not null)
        {
            writer.WriteAttributeString(AnnotationXml.NameAttribute, _name);
        }

        foreach (var locator in ContentLocators)
        {
            if (locator is ContentLocatorGroup group)
            {
                AnnotationXml.WriteElement(writer, AnnotationXml.LocatorGroupElement, group);
            }
            else if (locator is ContentLocator single)
            {
                AnnotationXml.WriteElement(writer, AnnotationXml.LocatorElement, single);
            }
        }

        foreach (var content in Contents)
        {
            content?.WriteTo(writer);
        }
    }

    /// <summary>Reports a change of the content locators.</summary>
    /// <param name="sender">The locators.</param>
    /// <param name="e">The collection change.</param>
    private void OnLocatorsChanged(object? sender, NotifyCollectionChangedEventArgs e) => _propertyChanged?.Invoke(this, new("Locators"));

    /// <summary>Reports a change of the XML content.</summary>
    /// <param name="sender">The content.</param>
    /// <param name="e">The collection change.</param>
    private void OnContentsChanged(object? sender, NotifyCollectionChangedEventArgs e) => _propertyChanged?.Invoke(this, new(nameof(Contents)));

    /// <summary>Reads the attributes of the resource element.</summary>
    /// <param name="reader">The reader, positioned on the resource element.</param>
    private void ReadAttributes(XmlReader reader)
    {
        var id = Guid.Empty;
        while (reader.MoveToNextAttribute())
        {
            if (reader.LocalName == AnnotationXml.IdAttribute)
            {
                id = XmlConvert.ToGuid(reader.Value);
            }
            else if (reader.LocalName == AnnotationXml.NameAttribute)
            {
                _name = reader.Value;
            }
            else if (!AnnotationXml.IsNamespaceDeclaration(reader))
            {
                throw new XmlException($"Unexpected attribute '{reader.LocalName}' on element '{AnnotationXml.ResourceElement}'.");
            }
        }

        if (id == Guid.Empty)
        {
            throw new XmlException($"The required attribute '{AnnotationXml.IdAttribute}' is missing on element '{AnnotationXml.ResourceElement}'.");
        }

        _id = id;
        _ = reader.MoveToContent();
    }
}
