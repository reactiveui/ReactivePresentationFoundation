// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Publishes collection and cached-view registration notifications.</summary>
public static partial class BindingOperations
{
    /// <summary>Occurs when the calling thread first registers a collection.</summary>
    public static event EventHandler<CollectionRegisteringEventArgs> CollectionRegistering;

    /// <summary>Occurs after a new collection view enters the calling thread's cache.</summary>
    public static event EventHandler<CollectionViewRegisteringEventArgs> CollectionViewRegistering;

    /// <summary>Announces a collection whose record has already been inserted.</summary>
    /// <param name="collection">The registered collection.</param>
    /// <param name="parent">The binding source item that supplied the collection.</param>
    internal static void OnCollectionRegistering(IEnumerable collection, object parent) =>
        CollectionRegistering?.Invoke(null, new(collection, parent));

    /// <summary>Announces a view that has already been cached.</summary>
    /// <param name="view">The registered view.</param>
    internal static void OnCollectionViewRegistering(CollectionView view) =>
        CollectionViewRegistering?.Invoke(null, new(view));
}

#nullable restore annotations
