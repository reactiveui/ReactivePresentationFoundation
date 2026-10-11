// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
using System.Collections;
using System.Globalization;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Creates the items of a property value.</summary>
internal abstract partial class ElementPropertyBase
{
    /// <inheritdoc/>
    public override IEnumerable<MarkupObject> Items => CreateItems();

    /// <summary>Gets the type of the keys of a dictionary.</summary>
    /// <param name="value">The dictionary.</param>
    /// <returns>The key type of its generic dictionary interface, or object.</returns>
    private static Type GetDictionaryKeyType(IDictionary value)
    {
        foreach (var interfaceType in RPF.XamlCollectionSchemaRegistry.GetInterfaces(value.GetType()))
        {
            if (interfaceType.IsGenericType && interfaceType.GetGenericTypeDefinition() == typeof(IDictionary<,>))
            {
                return interfaceType.GetGenericArguments()[0];
            }
        }

        return typeof(object);
    }

    /// <summary>Gets a value indicating whether a collection has no entries.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True for an empty collection.</returns>
    private static bool IsEmpty(object value)
    {
        if (value is not IEnumerable collection)
        {
            return false;
        }

        var enumerator = collection.GetEnumerator();
        using (enumerator as IDisposable)
        {
            return !enumerator.MoveNext();
        }
    }

    /// <summary>Gets the text that orders the entries of a dictionary.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The text of the key.</returns>
    private static string GetKeyText(DictionaryEntry entry) => Convert.ToString(entry.Key, CultureInfo.CurrentCulture);

    /// <summary>Creates the items of the value of the property.</summary>
    /// <returns>The items.</returns>
    private List<MarkupObject> CreateItems()
    {
        var value = Value;
        if (value is null)
        {
            return [new ElementMarkupObject(new NullExtension(), Manager)];
        }

        if (!IsWrittenAsItems(value))
        {
            return [CreateItem(value, true)];
        }

        if (value is IDictionary dictionary)
        {
            return CreateDictionaryItems(dictionary);
        }

        if (value is IEnumerable items)
        {
            return CreateEnumerableItems(items);
        }

        return [value is FrameworkElementFactory factory && PropertyType == typeof(FrameworkElementFactory)
            ? new FrameworkElementFactoryMarkupObject(factory, Manager)
            : CreateItem(value, true)];
    }

    /// <summary>Gets a value indicating whether a value is written as the items it contains instead of as one object.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when the value is a read-only collection or a collection the reader creates on its own.</returns>
    private bool IsWrittenAsItems(object value)
    {
        var descriptor = PropertyDescriptor;
        if (descriptor is null)
        {
            return false;
        }

        if (descriptor.IsReadOnly)
        {
            return true;
        }

        // The reader synthesizes the start element of these types when it reads them.
        return !PropertyIsAttached() &&
            PropertyType == value.GetType() &&
            (typeof(IList).IsAssignableFrom(PropertyType) ||
                typeof(IDictionary).IsAssignableFrom(PropertyType) ||
                typeof(Freezable).IsAssignableFrom(PropertyType) ||
                typeof(FrameworkElementFactory).IsAssignableFrom(PropertyType)) &&
            HasNoSerializableProperties(value) &&
            !IsEmpty(value);
    }

    /// <summary>Gets a value indicating whether the property is an attached property.</summary>
    /// <returns>True for attached properties.</returns>
    private bool PropertyIsAttached() => DependencyPropertyDescriptor.FromProperty(PropertyDescriptor) is { IsAttached: true };

    /// <summary>Gets a value indicating whether the only properties of a value are content.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when there is no property that is not content.</returns>
    private bool HasNoSerializableProperties(object value)
    {
        if (value is FrameworkElementFactory)
        {
            return true;
        }

        foreach (var property in new ElementMarkupObject(value, Manager).Properties)
        {
            if (!property.IsContent)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Creates the item of a value, converting it to a markup extension where that is possible.</summary>
    /// <param name="value">The value.</param>
    /// <param name="convertEnums">Whether enumeration values are converted to static extensions.</param>
    /// <returns>The item.</returns>
    private ElementMarkupObject CreateItem(object value, bool convertEnums) =>
        new(ElementProperty.CheckForMarkupExtension(typeof(object), value, Context, convertEnums), Manager);

    /// <summary>Creates the items of an enumerable value.</summary>
    /// <param name="items">The enumerable value.</param>
    /// <returns>The items.</returns>
    private List<MarkupObject> CreateEnumerableItems(IEnumerable items)
    {
        var result = new List<MarkupObject>();
        foreach (var o in items)
        {
            result.Add(CreateItem(o, false));
        }

        return result;
    }

    /// <summary>Creates the items of a dictionary in an order that is as deterministic as the text of its keys.</summary>
    /// <param name="dictionary">The dictionary.</param>
    /// <returns>The items, each with its key.</returns>
    private List<MarkupObject> CreateDictionaryItems(IDictionary dictionary)
    {
        var keyType = GetDictionaryKeyType(dictionary);
        var entries = new List<DictionaryEntry>(dictionary.Count);
        foreach (DictionaryEntry entry in dictionary)
        {
            entries.Add(entry);
        }

        // The order is not guaranteed to be deterministic: keys whose text is not unique are not ordered.
        entries.Sort(static (one, two) => StringComparer.CurrentCulture.Compare(GetKeyText(one), GetKeyText(two)));
        var result = new List<MarkupObject>(entries.Count);
        foreach (var entry in entries)
        {
            var subItem = CreateItem(entry.Value, false);
            subItem.SetKey(new(entry.Key, keyType, subItem));
            result.Add(subItem);
        }

        return result;
    }
}
