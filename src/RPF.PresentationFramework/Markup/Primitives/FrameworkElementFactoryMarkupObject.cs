// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/FrameworkElementFactoryMarkupObject.cs.
using System.ComponentModel;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes a <see cref="FrameworkElementFactory"/> and its property values and children for XAML serialization.</summary>
internal sealed class FrameworkElementFactoryMarkupObject : MarkupObject
{
    /// <summary>The factory.</summary>
    private readonly FrameworkElementFactory _factory;

    /// <summary>The context of the serializers of this object.</summary>
    private IValueSerializerContext _context;

    /// <summary>Initializes a new instance of the <see cref="FrameworkElementFactoryMarkupObject"/> class.</summary>
    /// <param name="factory">The factory.</param>
    /// <param name="manager">The manager that supplies the writing mode.</param>
    internal FrameworkElementFactoryMarkupObject(FrameworkElementFactory factory, XamlDesignerSerializationManager manager)
    {
        _factory = factory;
        Manager = manager;
    }

    /// <inheritdoc/>
    public override AttributeCollection Attributes => RPF.XamlWriterAttributeRegistry.GetAttributesForType(ObjectType);

    /// <inheritdoc/>
    public override Type ObjectType => _factory.Type ?? typeof(string);

    /// <inheritdoc/>
    public override object Instance => _factory;

    /// <summary>Gets the context of the serializers of this object.</summary>
    internal IValueSerializerContext Context => _context;

    /// <summary>Gets the manager that supplies the writing mode.</summary>
    internal XamlDesignerSerializationManager Manager { get; }

    /// <inheritdoc/>
    public override void AssignRootContext(IValueSerializerContext context) => _context = context;

    /// <inheritdoc/>
    internal override IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs)
    {
        if (_factory.Type is null)
        {
            if (_factory.Text is not null)
            {
                yield return new FrameworkElementFactoryStringContent(_factory, this);
            }

            yield break;
        }

        foreach (var pair in _factory.GetSerializableValues())
        {
            if (pair.Key != XmlAttributeProperties.XmlnsDictionaryProperty)
            {
                yield return new FrameworkElementFactoryProperty(pair.Key, pair.Value, this);
            }
        }

        if (_factory.FirstChild is null)
        {
            yield break;
        }

        yield return _factory.FirstChild.Type is null
            ? new FrameworkElementFactoryStringContent(_factory.FirstChild, this)
            : new FrameworkElementFactoryContent(_factory, this);
    }
}
