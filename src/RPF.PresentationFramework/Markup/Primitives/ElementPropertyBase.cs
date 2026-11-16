// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
using System.ComponentModel;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes a property of a live object, its value and how the value is written.</summary>
internal abstract partial class ElementPropertyBase : MarkupProperty
{
    /// <summary>The types a value serializer references when there is no serializer.</summary>
    private static readonly List<Type> EmptyTypes = [];

    /// <summary>The context of this property.</summary>
    private IValueSerializerContext _context;

    /// <summary>Whether <see cref="IsComposite"/> has been computed.</summary>
    private bool _isCompositeCalculated;

    /// <summary>The computed value of <see cref="IsComposite"/>.</summary>
    private bool _isComposite;

    /// <summary>Initializes a new instance of the <see cref="ElementPropertyBase"/> class.</summary>
    /// <param name="manager">The manager that supplies the writing mode.</param>
    protected ElementPropertyBase(XamlDesignerSerializationManager manager) => Manager = manager;

    /// <inheritdoc/>
    public override bool IsComposite => _isCompositeCalculated ? _isComposite : CalculateAndCacheIsComposite();

    /// <inheritdoc/>
    public override string StringValue => IsComposite ? string.Empty : Value as string ?? GetValueSerializer()?.ConvertToString(Value, Context) ?? string.Empty;

    /// <inheritdoc/>
    public override IEnumerable<Type> TypeReferences => GetValueSerializer()?.TypeReferences(Value, Context) ?? EmptyTypes;

    /// <summary>Gets the manager that supplies the writing mode.</summary>
    internal XamlDesignerSerializationManager Manager { get; }

    /// <summary>Gets the context of this property.</summary>
    protected IValueSerializerContext Context => _context ??= new ElementPropertyContext(this, GetItemContext());

    /// <summary>Gets the context of the item that owns the property.</summary>
    /// <returns>The context.</returns>
    protected abstract IValueSerializerContext GetItemContext();

    /// <summary>Gets the type of the object that owns the property.</summary>
    /// <returns>The type.</returns>
    protected abstract Type GetObjectType();

    /// <summary>Gets a value indicating whether a value can be converted to a string by a value serializer or a type converter.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when the value is written as text.</returns>
    protected bool CanConvertToString(object value)
    {
        if (value is null)
        {
            return false;
        }

        return GetValueSerializer()?.CanConvertToString(value, Context) == true;
    }

    /// <summary>Computes whether the value is written as elements and remembers the result.</summary>
    /// <returns>True when the value needs element syntax.</returns>
    private bool CalculateAndCacheIsComposite()
    {
        _isCompositeCalculated = true;
        _isComposite = CalculateIsComposite();
        return _isComposite;
    }

    /// <summary>Gets a value indicating whether the value is written as elements instead of text.</summary>
    /// <returns>True when the value needs element syntax.</returns>
    private bool CalculateIsComposite()
    {
        var value = Value;
        if (value is null || value is MarkupExtension)
        {
            return true;
        }

        if (value is string && PropertyType.IsAssignableFrom(typeof(object)))
        {
            return false;
        }

        return !CanConvertToString(value);
    }

    /// <summary>Gets the value serializer of the property.</summary>
    /// <returns>The serializer, or null.</returns>
    private ValueSerializer GetValueSerializer()
    {
        var descriptor = PropertyDescriptor;
        if (descriptor is null && DependencyProperty is { } property)
        {
            descriptor = DependencyPropertyDescriptor.FromProperty(property, GetObjectType());
        }

        return descriptor is not null
            ? MarkupSerializers.GetSerializerFor(descriptor, GetItemContext())
            : MarkupSerializers.GetSerializerFor(PropertyType, GetItemContext());
    }
}
