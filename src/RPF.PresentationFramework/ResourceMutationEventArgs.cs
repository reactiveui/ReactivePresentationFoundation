// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Identifies a changed resource key; null denotes a whole scope change.</summary>
/// <param name="key">The changed key.</param>
/// <param name="mergedChange">The affected merged dictionaries.</param>
internal sealed class ResourceMutationEventArgs(object? key, NotifyCollectionChangedEventArgs? mergedChange) : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ResourceMutationEventArgs"/> class for a change of the dictionaries of a theme, which names every key that can differ.</summary>
    /// <param name="changedKeys">The keys of the dictionaries that were added, removed or replaced.</param>
    /// <param name="scope">The element whose resources changed, or null when the application resources changed.</param>
    internal ResourceMutationEventArgs(HashSet<object> changedKeys, FrameworkElement? scope)
        : this((object?)null, (NotifyCollectionChangedEventArgs?)null)
    {
        ChangedKeys = changedKeys;
        Scope = scope;
    }

    /// <summary>Gets the keys that can differ after the change, or null when the change names one key or a whole scope.</summary>
    internal HashSet<object>? ChangedKeys { get; }

    /// <summary>Gets the element whose resources changed, which only its tree sees; null when the change reaches every element.</summary>
    internal FrameworkElement? Scope { get; }

    /// <summary>Checks affected keys without invoking value materialization hooks.</summary>
    /// <param name="resourceKey">The expression's resource key.</param>
    /// <returns>Whether this change can affect the key.</returns>
    internal bool Contains(object resourceKey)
    {
        if (ChangedKeys is { } changed)
        {
            return changed.Contains(resourceKey);
        }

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
