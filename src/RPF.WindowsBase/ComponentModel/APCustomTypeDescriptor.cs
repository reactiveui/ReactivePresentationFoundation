// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

#nullable disable annotations

namespace MS.Internal.ComponentModel;

/// <summary>Composes the parent component view with runtime attached-property discovery.</summary>
internal sealed class APCustomTypeDescriptor : ICustomTypeDescriptor
{
    /// <summary>The preceding component provider.</summary>
    private readonly ICustomTypeDescriptor _parent;

    /// <summary>The associated dependency object whose local state is queried.</summary>
    private readonly DependencyObject _instance;

    /// <summary>Initializes a new instance of the <see cref="APCustomTypeDescriptor"/> class.</summary>
    /// <param name="parent">The preceding provider descriptor.</param>
    /// <param name="instance">The actual component or associated dependency object.</param>
    internal APCustomTypeDescriptor(ICustomTypeDescriptor parent, object instance)
    {
        _parent = parent;
        _instance = (DependencyObject)TypeDescriptor.GetAssociation(typeof(DependencyObject), instance);
    }

    /// <inheritdoc/>
    public PropertyDescriptorCollection GetProperties() => GetProperties(null);

    /// <inheritdoc/>
    public PropertyDescriptorCollection GetProperties(Attribute[] attributes)
    {
        var filter = DependencyObjectProvider.ReadPropertyFilter(attributes);
        if (filter == PropertyFilterOptions.None)
        {
            return PropertyDescriptorCollection.Empty;
        }

        List<PropertyDescriptor> properties = [];
        var objectType = _instance.GetType();
        foreach (var property in DependencyProperty.CaptureRegisteredProperties())
        {
            if (DependencyPropertyDescriptor.IsDirectProperty(property, objectType))
            {
                continue;
            }

            var getter = DependencyPropertyDescriptor.FindAttachedGetter(property);
            if (getter is null && !DependencyPropertyDescriptor.HasPublicOwnerProperty(property))
            {
                continue;
            }

            var include = getter is not null
                ? IncludeAttached(property, filter)
                : (filter & PropertyFilterOptions.SetValues) != 0 && _instance.ContainsDescriptorValue(property);
            if (include)
            {
                properties.Add(DependencyObjectProvider.GetAttachedDescriptor(property, objectType));
            }
        }

        return new(properties.ToArray(), true);
    }

    /// <inheritdoc/>
    public AttributeCollection GetAttributes() => _parent.GetAttributes();

    /// <inheritdoc/>
    public string GetClassName() => _parent.GetClassName();

    /// <inheritdoc/>
    public string GetComponentName() => _parent.GetComponentName();

    /// <inheritdoc/>
    public TypeConverter GetConverter() => _parent.GetConverter();

    /// <inheritdoc/>
    public EventDescriptor GetDefaultEvent() => _parent.GetDefaultEvent();

    /// <inheritdoc/>
    public PropertyDescriptor GetDefaultProperty() => _parent.GetDefaultProperty();

    /// <inheritdoc/>
    public object GetEditor(Type editorBaseType) => _parent.GetEditor(editorBaseType);

    /// <inheritdoc/>
    public EventDescriptorCollection GetEvents() => _parent.GetEvents();

    /// <inheritdoc/>
    public EventDescriptorCollection GetEvents(Attribute[] attributes) => _parent.GetEvents(attributes);

    /// <inheritdoc/>
    public object GetPropertyOwner(PropertyDescriptor pd) => _parent.GetPropertyOwner(pd);

    /// <summary>Combines validity and set-state categories as native unions without reading property values.</summary>
    /// <param name="property">The attached registration.</param>
    /// <param name="filter">The selected categories.</param>
    /// <returns>Whether any selected category includes this property.</returns>
    private bool IncludeAttached(DependencyProperty property, PropertyFilterOptions filter)
    {
        const PropertyFilterOptions AnyState = PropertyFilterOptions.SetValues | PropertyFilterOptions.UnsetValues;
        const PropertyFilterOptions AnyValidity = PropertyFilterOptions.Valid | PropertyFilterOptions.Invalid;
        if ((filter & AnyState) == AnyState || (filter & AnyValidity) == AnyValidity)
        {
            return true;
        }

        if ((filter & AnyValidity) != 0 &&
            (DependencyObjectProvider.CanAttachProperty(property, _instance) ^ ((filter & AnyValidity) == PropertyFilterOptions.Invalid)))
        {
            return true;
        }

        return (filter & AnyState) != 0 &&
            (_instance.ContainsDescriptorValue(property) ^ ((filter & AnyState) == PropertyFilterOptions.UnsetValues));
    }
}
