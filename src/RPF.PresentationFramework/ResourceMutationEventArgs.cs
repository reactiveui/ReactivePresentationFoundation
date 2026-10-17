// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Identifies a changed resource key; null denotes a whole scope change.</summary>
/// <param name="key">The changed key.</param>
/// <param name="mergedChange">The affected merged dictionaries.</param>
internal sealed class ResourceMutationEventArgs(object? key, NotifyCollectionChangedEventArgs? mergedChange) : EventArgs
{
    /// <summary>Checks affected keys without invoking value materialization hooks.</summary>
    /// <param name="resourceKey">The expression's resource key.</param>
    /// <returns>Whether this change can affect the key.</returns>
    internal bool Contains(object resourceKey)
    {
        return mergedChange is null || mergedChange.Action == NotifyCollectionChangedAction.Reset
            ? key is null || Equals(key, resourceKey)
            : Contains(mergedChange.OldItems, resourceKey) || Contains(mergedChange.NewItems, resourceKey);
    }

    /// <summary>Checks a collection change's old or new dictionary list.</summary>
    /// <param name="items">The affected dictionaries.</param>
    /// <param name="resourceKey">The expression's key.</param>
    /// <returns>Whether an affected dictionary contains the key.</returns>
    private static bool Contains(IList? items, object resourceKey)
    {
        if (items is null)
        {
            return false;
        }

        foreach (ResourceDictionary dictionary in items)
        {
            if (dictionary.Contains(resourceKey))
            {
                return true;
            }
        }

        return false;
    }
}
