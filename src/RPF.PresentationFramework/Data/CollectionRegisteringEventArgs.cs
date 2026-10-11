// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Provides data for a collection registration notification.</summary>
public class CollectionRegisteringEventArgs : EventArgs
{
    /// <summary>Stores the registered collection.</summary>
    private readonly IEnumerable _collection;

    /// <summary>Stores the parent associated with the collection.</summary>
    private readonly object _parent;

    /// <summary>Initializes a new instance of the <see cref="CollectionRegisteringEventArgs"/> class.</summary>
    /// <param name="collection">The registered collection.</param>
    /// <param name="parent">The parent associated with the collection.</param>
    internal CollectionRegisteringEventArgs(IEnumerable collection, object parent = null)
    {
        _collection = collection;
        _parent = parent;
    }

    /// <summary>Gets the registered collection.</summary>
    public IEnumerable Collection => _collection;

    /// <summary>Gets the parent associated with the collection.</summary>
    public object Parent => _parent;
}
