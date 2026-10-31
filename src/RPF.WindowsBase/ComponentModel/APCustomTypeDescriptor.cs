// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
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
    [RequiresUnreferencedCode("PropertyDescriptor's PropertyType cannot be statically discovered.")]
    public PropertyDescriptorCollection GetProperties() => GetProperties(null);

    /// <inheritdoc/>
    [RequiresUnreferencedCode(
        "PropertyDescriptor's PropertyType cannot be statically discovered. " +
        "The public parameterless constructor or the 'Default' static field may be trimmed from the Attribute's Type.")]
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
            if (filter == PropertyFilterOptions.SetValues && !_instance.ContainsDescriptorValue(property))
            {
                continue;
            }

            var kind = DependencyObjectProvider.GetKind(property, objectType);
            var include = IncludeProperty(property, kind, filter);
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
    [RequiresUnreferencedCode(
        "Generic TypeConverters may require the generic types to be annotated. " +
        "For example, NullableConverter requires the underlying type to be DynamicallyAccessedMembers All.")]
    public TypeConverter GetConverter()
    {
        var converter = _parent.GetConverter();

        // Native WPF deliberately dereferences a null parent result, preserving NullReferenceException.
        return converter!.GetType().IsPublic ? converter : null;
    }

    /// <inheritdoc/>
    [RequiresUnreferencedCode("The built-in EventDescriptor implementation uses Reflection which requires unreferenced code.")]
    public EventDescriptor GetDefaultEvent() => _parent.GetDefaultEvent();

    /// <inheritdoc/>
    [RequiresUnreferencedCode("PropertyDescriptor's PropertyType cannot be statically discovered.")]
    public PropertyDescriptor GetDefaultProperty() => _parent.GetDefaultProperty();

    /// <inheritdoc/>
    [RequiresUnreferencedCode("Design-time attributes are not preserved when trimming. Types referenced by attributes like EditorAttribute and DesignerAttribute may not be available after trimming.")]
    public object GetEditor(Type editorBaseType) => _parent.GetEditor(editorBaseType);

    /// <inheritdoc/>
    public EventDescriptorCollection GetEvents() => _parent.GetEvents();

    /// <inheritdoc/>
    [RequiresUnreferencedCode("The public parameterless constructor or the 'Default' static field may be trimmed from the Attribute's Type.")]
    public EventDescriptorCollection GetEvents(Attribute[] attributes) => _parent.GetEvents(attributes);

    /// <inheritdoc/>
    public object GetPropertyOwner(PropertyDescriptor pd) => _parent.GetPropertyOwner(pd);

    /// <summary>Applies native attached categories or the local-only exposure of non-attached public registrations.</summary>
    /// <param name="property">The registration.</param>
    /// <param name="kind">Its stable lazy classification.</param>
    /// <param name="filter">The requested categories.</param>
    /// <returns>Whether this registration belongs in the extended view.</returns>
    private bool IncludeProperty(DependencyProperty property, DependencyObjectProvider.PropertyKind kind, PropertyFilterOptions filter)
    {
        if (filter == PropertyFilterOptions.SetValues)
        {
            return !kind.IsDirect && !kind.IsInternal;
        }

        return kind.IsAttached
            ? IncludeAttached(property, filter)
            : (filter & PropertyFilterOptions.SetValues) != 0 && _instance.ContainsDescriptorValue(property) && !kind.IsDirect && !kind.IsInternal;
    }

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
