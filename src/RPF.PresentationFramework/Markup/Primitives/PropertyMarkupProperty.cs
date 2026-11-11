// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Globalization;

#nullable disable annotations
namespace System.Windows.Markup.Primitives;

/// <summary>Describes a property of a live object and its value for XAML serialization.</summary>
internal sealed class PropertyMarkupProperty : MarkupProperty
{
    /// <summary>The name of the synthetic property that holds the entries of a collection object.</summary>
    internal const string ItemsName = "Items";

    /// <summary>The CLR descriptor, or null for an attached property.</summary>
    private readonly PropertyDescriptor _descriptor;

    /// <summary>Initializes a new instance of the <see cref="PropertyMarkupProperty"/> class.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="value">The property value.</param>
    /// <param name="propertyType">The declared property type.</param>
    /// <param name="isContent">Whether the property is the content property of its owner.</param>
    /// <param name="dependencyProperty">The dependency property, or null.</param>
    /// <param name="descriptor">The CLR property descriptor, or null for an attached property.</param>
    internal PropertyMarkupProperty(string name, object value, Type propertyType, bool isContent, DependencyProperty dependencyProperty = null, PropertyDescriptor descriptor = null)
    {
        Name = name;
        Value = value;
        PropertyType = propertyType;
        IsContent = isContent;
        DependencyProperty = dependencyProperty;
        _descriptor = descriptor;
    }

    /// <inheritdoc/>
    public override string Name { get; }

    /// <inheritdoc/>
    public override Type PropertyType { get; }

    /// <inheritdoc/>
    public override object Value { get; }

    /// <inheritdoc/>
    public override string StringValue
    {
        get => field ??= ConvertToText(Value);
    }

    /// <inheritdoc/>
    public override IEnumerable<Type> TypeReferences => Value is Type type ? [type] : [];

    /// <inheritdoc/>
    public override IEnumerable<MarkupObject> Items => CreateItems();

    /// <inheritdoc/>
    public override AttributeCollection Attributes => _descriptor?.Attributes ?? AttributeCollection.Empty;

    /// <inheritdoc/>
    public override PropertyDescriptor PropertyDescriptor => _descriptor;

    /// <inheritdoc/>
    public override DependencyProperty DependencyProperty { get; }

    /// <inheritdoc/>
    public override bool IsAttached => DependencyProperty is not null && _descriptor is null;

    /// <inheritdoc/>
    public override bool IsValueAsString => StringValue is not null;

    /// <inheritdoc/>
    public override bool IsContent { get; }

    /// <inheritdoc/>
    public override bool IsComposite => StringValue is null;

    /// <summary>Converts a value to its attribute text.</summary>
    /// <param name="value">The value to convert.</param>
    /// <returns>The text, or null when the value needs element syntax.</returns>
    private static string ConvertToText(object value)
    {
        switch (value)
        {
            case string text:
                return text;
            case DependencyProperty dp:
                return $"{dp.OwnerType.Name}.{dp.Name}";
            case Type type:
                return $"{{x:Type {type.Name}}}";
            case IEnumerable:
                return null;
        }

        return TryUseValueSerializer(value) ?? TryUseConverter(value);
    }

    /// <summary>Converts a value with its value serializer.</summary>
    /// <param name="value">The value to convert.</param>
    /// <returns>The text, or null when no serializer applies.</returns>
    private static string TryUseValueSerializer(object value)
    {
        try
        {
            var serializer = ValueSerializer.GetSerializerFor(value.GetType());
            return serializer?.CanConvertToString(value, null) == true ? serializer.ConvertToString(value, null) : null;
        }
        catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Converts a value with its type converter.</summary>
    /// <param name="value">The value to convert.</param>
    /// <returns>The text, or null when the converter cannot produce text.</returns>
    private static string TryUseConverter(object value)
    {
        var converter = TypeDescriptor.GetConverter(value.GetType());
        if (converter.GetType() == typeof(TypeConverter) || converter is CollectionConverter or ExpandableObjectConverter || !converter.CanConvertTo(typeof(string)))
        {
            return null;
        }

        try
        {
            return converter.ConvertToString(null, CultureInfo.InvariantCulture, value);
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Creates the markup objects of the value.</summary>
    /// <returns>The objects that make up the value.</returns>
    private List<MarkupObject> CreateItems()
    {
        var items = new List<MarkupObject>();
        if (Value is IDictionary dictionary)
        {
            foreach (DictionaryEntry entry in dictionary)
            {
                items.Add(new ElementMarkupObject(entry.Value, entry.Key));
            }
        }
        else if (Value is IEnumerable enumerable and not string)
        {
            foreach (var item in enumerable)
            {
                if (item is not null)
                {
                    items.Add(new ElementMarkupObject(item));
                }
            }
        }
        else if (Value is not null)
        {
            items.Add(new ElementMarkupObject(Value));
        }

        return items;
    }
}
