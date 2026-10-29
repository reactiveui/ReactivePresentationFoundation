// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Baml;

/// <summary>Maintains matched object and property scopes while reading component records.</summary>
internal sealed partial class BamlDocumentReader
{
    /// <summary>Retains declaring types for explicit attribute identifiers.</summary>
    private readonly Dictionary<short, short> _attributeOwners = [];

    /// <summary>Attaches a completed child to its exact receiving scope.</summary>
    /// <param name="parent">The parent object or property scope.</param>
    /// <param name="child">The completed value.</param>
    private static void Attach(object parent, object? child)
    {
        if (parent is PropertyFrame property)
        {
            if (property.HasValue)
            {
                throw new InvalidDataException("BAML complex property contains more than one value.");
            }

            Assign(property.Owner, property.Name, child);
            property.HasValue = true;
            return;
        }

        var element = (ElementFrame)parent;
        if (element.Value is FrameworkElementFactory factory && child is FrameworkElementFactory childFactory)
        {
            factory.AppendChild(childFactory);
        }
        else if (element.Value is FrameworkTemplate template && child is FrameworkElementFactory visualTree)
        {
            if (template.VisualTree is not null)
            {
                throw new InvalidDataException("BAML template contains more than one visual root.");
            }

            template.VisualTree = visualTree;
        }
        else if (element.ContentProperty is { } name)
        {
            var receiver = Property(element.RuntimeType, name);
            if (receiver.GetValue(element.Value) is IList list)
            {
                _ = list.Add(child);
            }
            else
            {
                Assign(element, name, child);
            }
        }
        else
        {
            AddContent(element.Value, child);
        }
    }

    /// <summary>Adds supported implicit object content.</summary>
    /// <param name="parent">The receiving runtime instance.</param>
    /// <param name="child">The completed child.</param>
    private static void AddContent(object parent, object? child)
    {
        if (parent is Panel panel && child is UIElement visual)
        {
            _ = panel.Children.Add(visual);
        }
        else if (parent is ContentControl content)
        {
            content.Content = child;
        }
        else if (parent is Border border && child is UIElement element)
        {
            border.Child = element;
        }
        else
        {
            throw new NotSupportedException($"BAML content for {parent.GetType().FullName} is not supported.");
        }
    }

    /// <summary>Gets the element receiving scalar property records.</summary>
    /// <returns>The currently open element.</returns>
    private ElementFrame CurrentElement() => _frames.TryPeek(out var frame) && frame is ElementFrame element
        ? element
        : throw new InvalidDataException("BAML record requires an open element scope.");

    /// <summary>Starts a single object-valued property scope.</summary>
    /// <returns>Whether the record was handled.</returns>
    private bool StartProperty()
    {
        var owner = CurrentElement();
        var name = Attribute(_reader.ReadInt16());
        _ = Property(owner.RuntimeType, name);
        _frames.Push(new PropertyFrame(owner, name));
        return true;
    }

    /// <summary>Closes a property only after exactly one completed value.</summary>
    /// <returns>Whether the record was handled.</returns>
    private bool EndProperty()
    {
        if (!_frames.TryPeek(out var frame) || frame is not PropertyFrame { HasValue: true })
        {
            throw new InvalidDataException("BAML complex property requires exactly one completed value and a matching end record.");
        }

        _ = _frames.Pop();
        return true;
    }

    /// <summary>Stores an explicit implicit-content receiver.</summary>
    /// <returns>Whether the record was handled.</returns>
    private bool ReadContentProperty()
    {
        var element = CurrentElement();
        element.ContentProperty = Attribute(_reader.ReadInt16());
        _ = Property(element.RuntimeType, element.ContentProperty);
        return true;
    }

    /// <summary>Constructs runtime objects or deferred template visual definitions.</summary>
    /// <param name="type">The element's resolved runtime type.</param>
    /// <returns>The object retained in the element scope.</returns>
    private object CreateElement(Type type)
    {
        return _frames.TryPeek(out var parent) && parent is ElementFrame { Value: FrameworkTemplate or FrameworkElementFactory }
            ? new FrameworkElementFactory(type)
            : Activator.CreateInstance(type) ?? throw new InvalidDataException($"Cannot create BAML type {type.FullName}.");
    }

    /// <summary>Retains an instance or deferred visual definition until its end record.</summary>
    /// <param name="value">The runtime value or factory.</param>
    /// <param name="runtimeType">The type described by the stream.</param>
    private sealed class ElementFrame(object value, Type runtimeType)
    {
        /// <summary>Gets the instance or deferred definition.</summary>
        internal object Value { get; } = value;

        /// <summary>Gets the described runtime type.</summary>
        internal Type RuntimeType { get; } = runtimeType;

        /// <summary>Gets or sets the explicitly selected content receiver.</summary>
        internal string? ContentProperty { get; set; }
    }

    /// <summary>Retains the exact owner of one complex property value.</summary>
    /// <param name="owner">The owning element scope.</param>
    /// <param name="name">The property name.</param>
    private sealed class PropertyFrame(ElementFrame owner, string name)
    {
        /// <summary>Gets the property owner.</summary>
        internal ElementFrame Owner { get; } = owner;

        /// <summary>Gets the property name.</summary>
        internal string Name { get; } = name;

        /// <summary>Gets or sets whether a complete object value was assigned.</summary>
        internal bool HasValue { get; set; }
    }
}
