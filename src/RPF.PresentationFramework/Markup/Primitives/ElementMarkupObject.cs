// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;

#nullable disable annotations
namespace System.Windows.Markup.Primitives;

/// <summary>Describes a live object and its serializable properties for XAML serialization.</summary>
internal sealed class ElementMarkupObject : MarkupObject
{
    /// <summary>The represented object.</summary>
    private readonly object _instance;

    /// <summary>Initializes a new instance of the <see cref="ElementMarkupObject"/> class.</summary>
    /// <param name="instance">The object to describe.</param>
    /// <param name="key">The dictionary key the object is stored under, or null.</param>
    internal ElementMarkupObject(object instance, object key = null)
    {
        _instance = instance;
        Key = key;
    }

    /// <inheritdoc/>
    public override Type ObjectType => _instance.GetType();

    /// <inheritdoc/>
    public override object Instance => _instance;

    /// <inheritdoc/>
    public override AttributeCollection Attributes => TypeDescriptor.GetAttributes(_instance.GetType());

    /// <summary>Gets the key of the object in the dictionary that contains it, or null.</summary>
    internal object Key { get; }

    /// <inheritdoc/>
    public override void AssignRootContext(IValueSerializerContext context)
    {
        // The serializer resolves services per property, so no root context is retained.
    }

    /// <inheritdoc/>
    internal override IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs)
    {
        var properties = new List<MarkupProperty>();
        var contentName = GetContentPropertyName(ObjectType);
        AddCollectionContent(properties);
        AddLocalDependencyValues(properties, contentName);
        AddClrProperties(properties, contentName);
        return properties;
    }

    /// <summary>Gets the name of the content property of a type.</summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns>The content property name, or null.</returns>
    private static string GetContentPropertyName(Type type) =>
        type.GetCustomAttributes(typeof(ContentPropertyAttribute), true) is [ContentPropertyAttribute attribute, ..] ? attribute.Name : null;

    /// <summary>Gets a value indicating whether a property is excluded from serialization.</summary>
    /// <param name="descriptor">The property descriptor.</param>
    /// <param name="instance">The owning object.</param>
    /// <returns>True when the property must not be written.</returns>
    private static bool IsExcluded(PropertyDescriptor descriptor, object instance)
    {
        if (descriptor.SerializationVisibility == DesignerSerializationVisibility.Hidden)
        {
            return true;
        }

        if (descriptor.IsReadOnly && descriptor.SerializationVisibility != DesignerSerializationVisibility.Content)
        {
            return true;
        }

        return DependencyPropertyDescriptor.FromProperty(descriptor) is not null || !descriptor.ShouldSerializeValue(instance);
    }

    /// <summary>Adds the entries of a list or dictionary as the content of the object.</summary>
    /// <param name="properties">The list that receives the property.</param>
    private void AddCollectionContent(List<MarkupProperty> properties)
    {
        if (_instance is string or not (IDictionary or IList))
        {
            return;
        }

        properties.Add(new PropertyMarkupProperty(PropertyMarkupProperty.ItemsName, _instance, _instance.GetType(), true));
    }

    /// <summary>Adds the dependency properties that hold a local value.</summary>
    /// <param name="properties">The list that receives the properties.</param>
    /// <param name="contentName">The content property name.</param>
    private void AddLocalDependencyValues(List<MarkupProperty> properties, string contentName)
    {
        if (_instance is not DependencyObject dependencyObject)
        {
            return;
        }

        var clrProperties = TypeDescriptor.GetProperties(_instance);
        var enumerator = dependencyObject.GetLocalValueEnumerator();
        while (enumerator.MoveNext())
        {
            var dp = enumerator.Current.Property;
            if (dp.ReadOnly || dependencyObject.GetValue(dp) is not { } value)
            {
                continue;
            }

            properties.Add(new PropertyMarkupProperty(dp.Name, value, dp.PropertyType, dp.Name == contentName, dp, clrProperties.Find(dp.Name, false)));
        }
    }

    /// <summary>Adds the serializable CLR properties that are not backed by a dependency property.</summary>
    /// <param name="properties">The list that receives the properties.</param>
    /// <param name="contentName">The content property name.</param>
    private void AddClrProperties(List<MarkupProperty> properties, string contentName)
    {
        foreach (PropertyDescriptor descriptor in TypeDescriptor.GetProperties(_instance))
        {
            if (!IsExcluded(descriptor, _instance) && descriptor.GetValue(_instance) is { } value)
            {
                properties.Add(new PropertyMarkupProperty(descriptor.Name, value, descriptor.PropertyType, descriptor.Name == contentName, null, descriptor));
            }
        }
    }
}
