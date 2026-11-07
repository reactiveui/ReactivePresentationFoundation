// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows;

#nullable disable annotations

namespace MS.Internal.ComponentModel;

/// <summary>Preserves CLR component identity while composing native dependency-property operations and metadata.</summary>
internal sealed class DependencyObjectPropertyDescriptor : PropertyDescriptor
{
    /// <summary>The original component type, independent of the requested metadata type.</summary>
    private readonly Type _componentType;

    /// <summary>The uncached native adapter avoids provider/property-enumeration recursion.</summary>
    private readonly DependencyPropertyDescriptor _operations;

    /// <summary>Initializes a new instance of the <see cref="DependencyObjectPropertyDescriptor"/> class.</summary>
    /// <param name="property">The CLR descriptor.</param>
    /// <param name="dependencyProperty">The actual registration.</param>
    /// <param name="objectType">The requested metadata type.</param>
    internal DependencyObjectPropertyDescriptor(PropertyDescriptor property, DependencyProperty dependencyProperty, Type objectType)
        : base(property.Name, null)
    {
        _componentType = property.ComponentType;
        _operations = DependencyPropertyDescriptor.CreateOperationalDescriptor(property, dependencyProperty, objectType);
    }

    /// <summary>Initializes a new instance of the <see cref="DependencyObjectPropertyDescriptor"/> class.</summary>
    /// <param name="dependencyProperty">The attached registration.</param>
    /// <param name="objectType">The actual target type.</param>
    internal DependencyObjectPropertyDescriptor(DependencyProperty dependencyProperty, Type objectType)
        : base($"{dependencyProperty.OwnerType.Name}.{dependencyProperty.Name}", null)
    {
        _componentType = objectType;
        _operations = DependencyPropertyDescriptor.CreateAttachedOperationalDescriptor(dependencyProperty, objectType);
    }

    /// <inheritdoc/>
    public override Type ComponentType => _componentType;

    /// <inheritdoc/>
    public override Type PropertyType => _operations.PropertyType;

    /// <inheritdoc/>
    public override bool IsReadOnly => _operations.IsReadOnly;

    /// <inheritdoc/>
    public override bool SupportsChangeEvents => true;

    /// <inheritdoc/>
    public override AttributeCollection Attributes => _operations.Attributes;

    /// <inheritdoc/>
    public override TypeConverter Converter
    {
        [RequiresUnreferencedCode("The property converter may require types that cannot be statically discovered.")]
        get => _operations.GetUnderlyingConverter();
    }

    /// <summary>Gets the dependency-property identity without evaluating component attributes.</summary>
    internal DependencyProperty DependencyProperty => _operations.DependencyProperty;

    /// <summary>Gets whether this adapter represents an attached property.</summary>
    internal bool IsAttached => _operations.IsAttached;

    /// <inheritdoc/>
    public override object GetValue(object component) => _operations.GetValue(component);

    /// <inheritdoc/>
    public override void SetValue(object component, object value) => _operations.SetValue(component, value);

    /// <inheritdoc/>
    public override bool CanResetValue(object component) => _operations.CanResetValue(component);

    /// <inheritdoc/>
    public override void ResetValue(object component) => _operations.ResetValue(component);

    /// <inheritdoc/>
    public override bool ShouldSerializeValue(object component) => _operations.ShouldSerializeValue(component);

    /// <inheritdoc/>
    public override void AddValueChanged(object component, EventHandler handler) => _operations.AddValueChanged(component, handler);

    /// <inheritdoc/>
    public override void RemoveValueChanged(object component, EventHandler handler) => _operations.RemoveValueChanged(component, handler);

    /// <inheritdoc/>
    [RequiresUnreferencedCode("The property type and attributes cannot be statically discovered.")]
    public override PropertyDescriptorCollection GetChildProperties(object instance, Attribute[] filter) => _operations.GetChildProperties(instance, filter);

    /// <inheritdoc/>
    [RequiresUnreferencedCode("Design-time editor types may not be preserved when trimming.")]
    public override object GetEditor(Type editorBaseType) => _operations.GetEditor(editorBaseType);
}
