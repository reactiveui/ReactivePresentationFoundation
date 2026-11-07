// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;

namespace System.Windows.Data;

/// <summary>Describes source item properties without caching instance-dependent metadata.</summary>
public partial class ListCollectionView
{
#nullable disable annotations

    /// <summary>Gets a fresh description of the properties exposed by source items.</summary>
    public ReadOnlyCollection<ItemPropertyInfo> ItemProperties => DescribeItemProperties(GetItemPropertyDescriptors());

    /// <summary>Wraps native property descriptors in independent public metadata objects.</summary>
    /// <param name="descriptors">The discovered property descriptors.</param>
    /// <returns>A fresh collection when the item shape is known.</returns>
    private static ReadOnlyCollection<ItemPropertyInfo> DescribeItemProperties(IEnumerable descriptors)
    {
        ReadOnlyCollection<ItemPropertyInfo> result = null;
        if (descriptors is not null)
        {
            List<ItemPropertyInfo> properties = [];
            foreach (var property in descriptors)
            {
                if (property is PropertyDescriptor descriptor)
                {
                    properties.Add(new(descriptor.Name, descriptor.PropertyType, descriptor));
                }
                else if (property is PropertyInfo info)
                {
                    properties.Add(new(info.Name, info.PropertyType, info));
                }
            }

            result = properties.AsReadOnly();
        }

        return result;
    }

    /// <summary>Reads source metadata without evaluating item property values.</summary>
    /// <returns>The source's descriptor sequence, when its item shape is known.</returns>
    private IEnumerable GetItemPropertyDescriptors()
    {
        if (SourceList is ITypedList typedList)
        {
            return typedList.GetItemProperties(null);
        }

        var itemType = RPF.CollectionViewTypeRegistry.ResolveGenericItemType(SourceList.GetType());
        if (itemType is not null)
        {
            return RPF.RuntimeTypeRegistry.GetPropertiesForType(itemType);
        }

        if (IsRefreshDeferred)
        {
            throw new InvalidOperationException("Cannot change or check the contents or Current position of CollectionView while Refresh is being deferred.");
        }

        IEnumerable properties = null;
        foreach (var item in UsesLocalArray || Groups is not null ? (IEnumerable)this : SourceList)
        {
            if (item is null || ReferenceEquals(item, NewItemPlaceholder))
            {
                continue;
            }

            properties = item is ICustomTypeProvider provider
                ? RPF.RuntimeTypeRegistry.GetCustomTypeProperties(provider.GetCustomType())
                : RPF.RuntimeTypeRegistry.GetPropertiesForInstance(item);
            break;
        }

        return properties;
    }

#nullable restore annotations
}
