// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

namespace System.Windows.Annotations;

/// <summary>Holds a named resource of an annotation, such as an anchor or cargo, with its content locators and XML content.</summary>
public sealed class AnnotationResource : IXmlSerializable, INotifyPropertyChanged
{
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
    public AnnotationResource(Guid id) => Id = id;

    /// <summary>Initializes a new instance of the <see cref="AnnotationResource"/> class with a new identifier and a name.</summary>
    /// <param name="name">The name.</param>
    public AnnotationResource(string name)
        : this(Guid.NewGuid()) => _name = name;

    /// <summary>Raised when a property of the resource changes.</summary>
    event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    /// <summary>Gets the content locators of the resource.</summary>
    public Collection<ContentLocatorBase> ContentLocators { get; } = new();

    /// <summary>Gets the XML content of the resource.</summary>
    public Collection<XmlElement> Contents { get; } = new();

    /// <summary>Gets the identifier of the resource.</summary>
    public Guid Id { get; }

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

    /// <summary>Gets the XML schema of the resource, which is not defined.</summary>
    /// <returns>Null.</returns>
    public XmlSchema? GetSchema() => null;

    /// <summary>Reads the resource from XML, which is not supported yet.</summary>
    /// <param name="reader">The reader.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public void ReadXml(XmlReader reader) =>
        throw new NotSupportedException("Reading annotation resources from XML is not supported yet.");

    /// <summary>Writes the resource to XML, which is not supported yet.</summary>
    /// <param name="writer">The writer.</param>
    /// <exception cref="NotSupportedException">Always thrown.</exception>
    public void WriteXml(XmlWriter writer) =>
        throw new NotSupportedException("Writing annotation resources to XML is not supported yet.");
}
